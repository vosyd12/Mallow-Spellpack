using UnityEngine;

// 비눗방울의 확산 이동과 접촉 폭발을 관리한다.
[RequireComponent(typeof(SpriteRenderer))]
public class FloatingBubble : SkillActor
{
    [SerializeField, Min(0.1f)] private float _speed = 1.6f; // 초당 확산 거리
    [SerializeField, Min(0.1f)] private float _blastRadius = 1.1f; // 접촉 폭발 반경

    private Vector2 _direction;
    private float _phase;

    // 크기는 접촉 반경에만 반영하고 폭발 피해는 동일하게 유지한다.
    public void Launch(SkillCast cast, Vector2 direction, float size)
    {
        Begin(cast, 0.32f * size * cast.Area, 4f * cast.Duration);
        _direction = direction;
        _phase = Random.Range(0f, 2f * Mathf.PI);
    }

    // 생성 위치에서 시작하도록 초기 위상의 변위를 뺀다.
    protected override Vector2 PositionAt(float time)
    {
        float sway = Mathf.Sin(time * 3f + _phase) - Mathf.Sin(_phase);
        return Origin + _direction * (_speed * Cast.Speed * time)
            + Vector2.Perpendicular(_direction) * (0.22f * sway);
    }

    // 자연 만료 시에는 폭발하거나 웅덩이를 만들지 않는다.
    protected override void OnHit(Enemy enemy, Vector2 center)
    {
        Cast.Blast(center, _blastRadius * Cast.Area, Color.cyan);
        Finish();
    }
}
