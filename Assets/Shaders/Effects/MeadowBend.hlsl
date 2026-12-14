#ifndef MALLOW_MEADOW_BEND_INCLUDED
#define MALLOW_MEADOW_BEND_INCLUDED

// GrassInteraction.MaxTrailCount와 같은 크기. 위치의 z는 Time.time 기록값이다.
#define MEADOW_TRAIL_CAPACITY 10
float4 _VegetationTrailPositions[MEADOW_TRAIL_CAPACITY];
float4 _VegetationTrailMovements[MEADOW_TRAIL_CAPACITY];
float _VegetationTrailCount;
float _VegetationTrailDuration;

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

void MeadowBend_float(float3 Local, float2 PlayerPosition, float2 PlayerMovement,
    float InverseRadiusSquared, float4 PulseData, float InverseHeight, float RootLock,
    float WindStrength, float WindSpeed, float PlayerBend, float PulseBend,
    float PulseWidth, out float3 Bent)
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

    // 동시 접촉과 돌풍에도 잎이 과도하게 늘어나지 않도록 제한한다.
    float weight = h * (0.5 + 0.5 * h);
    Bent.xy += clamp(bend, float2(-0.78, -0.38), float2(0.78, 0.38)) * weight / max(InverseHeight, 0.01);
}
#endif
