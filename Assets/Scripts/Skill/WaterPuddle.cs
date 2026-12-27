using System.Collections.Generic;
using UnityEngine;

// 물방울이 적중한 위치에서 웅덩이의 범위와 수명을 관리한다.
// 도메인 재로드를 꺼도 이전 플레이의 정적 상태가 다음 실행에 남지 않도록 초기화한다.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class WaterPuddle : MonoBehaviour
{
    private const float MovementMultiplier = 0.65f; // 모든 웅덩이의 공통 이동 배율

    private static readonly HashSet<WaterPuddle> ActivePuddles =
        new HashSet<WaterPuddle>();

    [SerializeField, Min(0.1f)]
    private float _lifetime = 2f;               // 생성 후 유지 시간(초)

    [SerializeField, Min(0.1f)]
    private float _visualReferenceRadius = 1f;  // 프리팹 외형의 제작 기준 반경(월드 단위)

    private Vector2 _center;
    private float _radiusSquared;
    private float _expiresAt;

    // 발사 시 확정한 반경을 감속 범위와 프리팹 외형에 함께 적용한다.
    public void Initialize(float radius, float durationMultiplier)
    {
        _center = transform.position;
        _radiusSquared = radius * radius;

        float visualScale = radius / _visualReferenceRadius;
        Vector3 scale = transform.localScale;
        scale.x *= visualScale;
        scale.y *= visualScale;
        transform.localScale = scale;

        float duration = _lifetime * durationMultiplier;
        _expiresAt = Time.time + duration;

        Destroy(gameObject, duration);
    }

    // 낙뢰 중심 center와 반경 radius가 웅덩이에 닿는지 검사하고 연출용 월드 반경을 돌려준다.
    private bool OverlapsStrike(Vector2 center, float radius, out float puddleRadius)
    {
        puddleRadius = Mathf.Sqrt(_radiusSquared);
        float reach = radius + puddleRadius; // 두 원이 닿을 수 있는 최대 중심 거리
        return (center - _center).sqrMagnitude <= reach * reach;
    }

    // 낙뢰 중심 center와 월드 반경 radius에 닿은 유효한 웅덩이만 한 번씩 표시한다.
    public static void ShowConduction(Vector2 center, float radius)
    {
        foreach (WaterPuddle puddle in ActivePuddles)
        {
            // 만료된 웅덩이는 제외하고 실제로 겹친 반경 r만 연출에 전달한다.
            if (Time.time < puddle._expiresAt && puddle.OverlapsStrike(center, radius, out float r))
            {
                SkillVfx.Current?.Conduct(puddle._center, r);
            }
        }
    }

    // 활성화된 웅덩이를 공통 범위 조회에 등록한다.
    private void OnEnable()
    {
        ActivePuddles.Add(this);
    }

    // 수명 종료나 비활성화로 사라진 웅덩이를 조회 목록에서 뺀다.
    private void OnDisable()
    {
        ActivePuddles.Remove(this);
    }

    // 현재 위치를 덮는 웅덩이가 있으면 고정 감속 배율을 한 번 반환한다.
    public static float GetMovementMultiplier(Vector2 position)
    {
        float now = Time.time;

        foreach (WaterPuddle puddle in ActivePuddles)
        {
            // 만료된 웅덩이는 제거를 기다리는 프레임에도 감속에서 제외한다.
            if (now >= puddle._expiresAt)
            {
                continue;
            }

            // 포함된 웅덩이 하나만으로 배율을 정해 중첩 감속을 방지한다.
            if ((position - puddle._center).sqrMagnitude <= puddle._radiusSquared)
            {
                return MovementMultiplier;
            }
        }

        return 1f;
    }

    // 낙뢰 범위가 닿은 웅덩이 안의 적만 추가 타격 후보가 된다.
    public static bool Conducts(Vector2 center, float radius, Vector2 target)
    {
        foreach (WaterPuddle puddle in ActivePuddles)
        {
            if (Time.time >= puddle._expiresAt ||
                (target - puddle._center).sqrMagnitude > puddle._radiusSquared)
            {
                continue;
            }

            // target을 포함하는 웅덩이가 낙뢰에 닿으면 전도된다.
            if (puddle.OverlapsStrike(center, radius, out _))
            {
                return true;
            }
        }

        return false;
    }
}
