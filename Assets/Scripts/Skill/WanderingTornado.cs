using UnityEngine;

// 회오리의 나선형 이동과 접촉 피해를 관리한다.
[RequireComponent(typeof(SpriteRenderer))]
public class WanderingTornado : SkillActor
{
    [SerializeField, Min(0.1f)] 
    private float _reach = 6f; // 최종 확산 반경

    private float _start;
    private float _turns;

    // 시전 시점의 위치와 시작 각도를 유지한다.
    public void Launch(SkillCast cast, float angle, float turns)
    {
        Begin(cast, 0.6f * cast.Area, 3f * cast.Duration);

        _start = angle;
        _turns = turns;
    }

    // 각도와 반경을 함께 늘려 발동 위치에서 나선형으로 이동한다.
    protected override Vector2 PositionAt(float time)
    {
        float progress = Mathf.Clamp01(time / Lifetime);
        float angle = _start + progress * _turns * 2f * Mathf.PI;

        return Origin + new Vector2(
                        Mathf.Cos(angle), 
                        Mathf.Sin(angle)) * 
                        (_reach * Cast.Area * progress);
    }

    // 같은 회오리가 겹쳐 있는 동안 적별 재타격 간격을 적용한다.
    protected override void OnHit(Enemy enemy, Vector2 center)
    {
        RepeatHit(enemy, center, 0.45f);
    }
}
