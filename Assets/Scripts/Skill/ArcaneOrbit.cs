using UnityEngine;

// 플레이어를 중심으로 등속 공전하며 접촉 피해를 관리한다.
[RequireComponent(typeof(SpriteRenderer))]
public class ArcaneOrbit : SkillActor
{
    [SerializeField, Min(0.1f)] private float _distance = 1.9f; // 공전 반경
    [SerializeField, Min(1f)] private float _degrees = 145f; // 초당 공전 각도

    private float _start;

    // 첫 이동 검사에서 중심부터 위성까지의 빈 공간을 타격하지 않게 한다.
    public void Launch(SkillCast cast, float angle)
    {
        Begin(cast, 0.32f * cast.Area, 5f * cast.Duration);
        _start = angle;
        transform.position = PositionAt(0f);
    }

    // 레벨과 관계없이 같은 각속도로 현재 플레이어 주변을 돈다.
    protected override Vector2 PositionAt(float time)
    {
        float angle = _start + time * _degrees * Mathf.Deg2Rad;
        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _distance;
        return (Vector2)Cast.Owner.transform.position + offset;
    }

    // 각 위성이 독립적으로 적별 재타격 시간을 관리한다.
    protected override void OnHit(Enemy enemy, Vector2 center)
    {
        RepeatHit(enemy, center, 0.5f);
    }
}
