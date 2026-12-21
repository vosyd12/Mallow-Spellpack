#ifndef MALLOW_MEADOW_BEND_INCLUDED
#define MALLOW_MEADOW_BEND_INCLUDED

// GrassInteraction.MaxTrailCount와 같은 크기. 위치의 z는 Time.time 기록값이다.
#define MEADOW_TRAIL_CAPACITY 10
float4 _VegetationTrailPositions[MEADOW_TRAIL_CAPACITY];
float4 _VegetationTrailMovements[MEADOW_TRAIL_CAPACITY];
float _VegetationTrailCount;
float _VegetationTrailDuration;

// GrassInteraction.LandingCapacity와 같은 크기다.
#define MEADOW_LANDING_CAPACITY 8
float4 _VegetationLandingData[MEADOW_LANDING_CAPACITY];
float _VegetationLandingStrengths[MEADOW_LANDING_CAPACITY];
float _VegetationLandingCount;
float _VegetationLandingDuration;

// 세로로 통과할 때 잎을 진행 경로 양옆으로 밀어낸다.
float2 MeadowPush(float2 motion, float dx)
{
    float side = clamp(dx * 3.5, -1.0, 1.0);
    return float2(motion.x + side * abs(motion.y), motion.y * 0.32);
}

float2 MeadowRecovery(float2 root, float x, float invRadiusSq)
{
    float best = 0.0;
    float age = 0.0;
    float2 push = 0.0;
    int count = clamp((int)_VegetationTrailCount, 0, MEADOW_TRAIL_CAPACITY);
    float duration = max(_VegetationTrailDuration, 0.001);

    // 순환 버퍼의 저장 순서와 관계없이 가까운 흔적을 고르고 오래된 흔적은 감쇠한다.
    [loop]
    for (int i = 0; i < count; ++i)
    {
        float3 samplePos = _VegetationTrailPositions[i].xyz;
        float elapsed = _Time.y - samplePos.z;
        if (elapsed < 0.0 || elapsed >= duration)
            continue;

        float2 delta = root - samplePos.xy;
        float t = elapsed / duration;
        float score = saturate(1.0 - dot(delta, delta) * invRadiusSq) * (1.0 - t);
        if (score > best)
        {
            best = score;
            age = t;
            push = MeadowPush(_VegetationTrailMovements[i].xy, x - samplePos.x);
        }
    }
    return push * best * cos(7.85 * age);
}

float2 MeadowLandingPush(float2 root)
{
    float2 push = 0.0;
    float duration = max(_VegetationLandingDuration, 0.001);
    int count = clamp((int)_VegetationLandingCount, 0, MEADOW_LANDING_CAPACITY);

    [loop]
    for (int i = 0; i < count; ++i)
    {
        float4 landing = _VegetationLandingData[i];
        float elapsed = _Time.y - landing.z;
        float2 offset = root - landing.xy;
        float distance = length(offset);

        if (elapsed < 0.0 || elapsed >= duration || distance >= landing.w)
            continue;

        float proximity = 1.0 - smoothstep(landing.w * 0.28, landing.w, distance);
        float recovery = 1.0 - smoothstep(0.0, duration, elapsed);
        float2 outward = offset / max(distance, 0.001);
        // 바로 밑의 풀도 눌리도록 아래 방향을 더하고 주변 풀은 좌우로 밀어낸다.
        float2 bend = float2(outward.x, -0.48);
        push += bend * proximity * recovery * _VegetationLandingStrengths[i];
    }

    return push;
}

void MeadowBend_float(float3 Local, float2 PlayerPosition, float2 PlayerMovement,
    float InverseRadiusSquared, float4 PulseData, float InverseHeight, float RootLock,
    float WindStrength, float WindSpeed, float PlayerBend, float PulseBend,
    float PulseWidth, float LandingBend, out float3 Bent)
{
    Bent = Local;
    float h = saturate((Local.y * InverseHeight - RootLock) / max(1.0 - RootLock, 0.01));
    if (h <= 0.0)
        return;

    float2 world = TransformObjectToWorld(Local).xy;
    float2 root = TransformObjectToWorld(float3(0, 0, 0)).xy;
    float phase = dot(world, float2(-1.65, 0.81)) + _Time.y * WindSpeed;
    // 이웃 식생이 공유하는 느린 바람 위에 잎 끝의 빠른 떨림을 섞는다.
    float gust = smoothstep(0.18, 0.98, sin(dot(root, float2(-0.68, 0.31)) + _Time.y * 1.13));
    float flutter = sin(phase * 3.3 + world.x * 6.2);
    float breeze = sin(phase) * (0.78 + 0.32 * gust) + 0.66 * gust + 0.18 * h * flutter;
    float2 bend = float2(WindStrength * breeze, 0.0);

    if (InverseRadiusSquared > 0.0 && PlayerBend > 0.0)
    {
        float2 offset = root - PlayerPosition;
        float nearPlayer = saturate(1.0 - dot(offset, offset) * InverseRadiusSquared);
        float2 contact = MeadowPush(PlayerMovement, world.x - PlayerPosition.x) * nearPlayer;
        float2 recovery = MeadowRecovery(root, world.x, InverseRadiusSquared);
        float influence = saturate(length(PlayerMovement) * nearPlayer);
        bend += PlayerBend * (contact + recovery * (1.0 - influence));
    }

    // 스킬의 실제 반경 안에서 파면이 도착한 뒤 한 번 되튀고 잔풍이 사라진다.
    if (PulseData.z > 0.0)
    {
        float2 delta = root - PulseData.xy;
        float dist = max(length(delta), 0.001);
        float ratio = dist / PulseData.z;
        float age = PulseData.w - 0.40 * ratio;
        float width = max(PulseWidth * 0.48, 0.01);
        float wave = smoothstep(0.0, width, age) * (1.0 - smoothstep(width, 2.0 * width, age));
        float recoil = smoothstep(1.6 * width, 2.5 * width, age) * (1.0 - smoothstep(2.5 * width, 3.5 * width, age));
        float tail = smoothstep(3.0 * width, 4.0 * width, age) * (1.0 - smoothstep(4.0 * width, 5.0 * width, age));
        float strength = (wave - 0.42 * recoil + 0.13 * tail) * (1.0 - smoothstep(0.8, 1.0, ratio));
        strength *= 1.0 - smoothstep(0.85, 1.0, PulseData.w);
        bend += (delta / dist) * float2(1.0, 0.55) * PulseBend * strength;
    }

    if (LandingBend > 0.0 && _VegetationLandingCount > 0)
        bend += LandingBend * MeadowLandingPush(root);

    // 여러 반응이 겹쳐도 잎이 과도하게 늘어나지 않도록 제한한다.
    float weight = h * (0.5 + 0.5 * h);
    Bent.xy += clamp(bend, float2(-0.78, -0.38), float2(0.78, 0.38)) * weight / max(InverseHeight, 0.01);
}

// 나무의 변형 후 월드 좌표와 원본 스프라이트 알파만 사용한다.
void MeadowCutout_float(float SourceAlpha, float3 World, float2 PlayerPosition,
    float Active, float Radius, float Softness, float MinAlpha, float OffsetY,
    float Speed, out float Result)
{
    Result = SourceAlpha;
    if (Active < 0.5 || Radius <= 0.0 || SourceAlpha <= 0.0)
        return;

    float rootY = TransformObjectToWorld(float3(0, 0, 0)).y;
    float2 delta = World.xy - PlayerPosition - float2(0.0, OffsetY);
    float d2 = dot(delta, delta);
    float outer = Radius + max(Softness, 0.001);
    if (PlayerPosition.y <= rootY || d2 >= outer * outer)
        return;

    float innerAlpha = saturate(MinAlpha);
    if (d2 <= Radius * Radius)
    {
        Result = SourceAlpha * innerAlpha;
        return;
    }

    // 나무 앞뒤를 넘을 때 경계만 완화한다. 이전 위치로 마스크를 늘리지 않는다.
    float fade = smoothstep(Radius, outer, sqrt(d2));
    float rate = max(Speed, 0.01);
    float transition = 0.0;
    [loop]
    for (int i = 0; i < min((int)_VegetationTrailCount, MEADOW_TRAIL_CAPACITY); ++i)
    {
        float3 samplePos = _VegetationTrailPositions[i].xyz;
        float age = _Time.y - samplePos.z;
        if (samplePos.y > rootY || age < 0.0 || age * rate >= 1.0)
            continue;

        transition = max(transition, 1.0 - age * rate);
    }

    fade += transition * fade * (1.0 - fade);
    Result = SourceAlpha * lerp(innerAlpha, 1.0, fade);
}

#endif
