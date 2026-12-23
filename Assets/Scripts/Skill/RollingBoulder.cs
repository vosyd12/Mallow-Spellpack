using UnityEngine;

// 바위의 직선 이동, 관통 피해와 약한 넉백을 관리한다.
[RequireComponent(typeof(SpriteRenderer))]
public class RollingBoulder : SkillActor
{
    [SerializeField, Min(0.1f)] private float _speed = 6f; // 초당 이동 거리
    [SerializeField, Min(0f)] private float _push = 3f; // 넉백 속도

    private readonly System.Collections.Generic.HashSet<Enemy> _hit = new();
    private Vector2 _direction;
    private Camera _camera;

    // 레벨로 커지는 크기와 충돌 반경을 일치시킨다.
    public void Launch(SkillCast cast, Vector2 direction, float size, Camera camera)
    {
        Begin(cast, 0.45f * size * cast.Area, 8f * cast.Duration);
        _direction = direction;
        _camera = camera;
    }

    // 구르며 직진하고 화면을 벗어나면 제거한다.
    protected override Vector2 PositionAt(float time)
    {
        float distance = time * _speed * Cast.Speed;
        Vector2 next = Origin + _direction * distance;
        transform.rotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(_direction.x) * distance * 110f);
        if (_camera == null)
        {
            Finish();
            return next;
        }

        Vector3 view = _camera.WorldToViewportPoint(next);
        if (view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f)
        {
            Finish();
        }

        return next;
    }

    // 바위 하나가 같은 적을 관통하는 동안 한 번만 타격한다.
    protected override void OnHit(Enemy enemy, Vector2 center)
    {
        if (_hit.Add(enemy))
        {
            Cast.Hit(enemy, _direction, _push);
        }
    }
}
