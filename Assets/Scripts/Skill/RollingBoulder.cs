using UnityEngine;

// 바위의 직선 이동, 관통 피해와 약한 넉백을 관리한다.
public class RollingBoulder : SkillActor
{
    [SerializeField] private SpriteRenderer _stone; // 바닥 그림자와 독립적으로 회전하는 본체
    [SerializeField, Min(0f)] private float _spin = 1.65f; // 실제 구름 각도에 곱하는 연출 배율
    [SerializeField] private SpriteRenderer _contactShadow; // 돌 바로 아래에서 지면 접촉을 보여주는 짙은 그림자
    [SerializeField, Range(0f, 0.08f)] private float _rollLift = 0.035f; // 바위 지름 대비 최대 들림 비율
    private Vector3 _stoneOrigin; // 발사 시 저장한 본체의 기준 위치
    private Vector3 _shadowScale; // 바위가 땅에 붙었을 때의 그림자 크기
    private Color _shadowColor; // 지면에 닿을 때 복구할 그림자 색과 농도
    private float _degreesPerUnit; // 발사할 때 정한 월드 거리 1당 회전각(도), 부호는 회전 방향
    [SerializeField, Min(0.1f)] 
    private float _speed = 6f; // 초당 이동 거리
    [SerializeField, Min(0f)] 
    private float _push = 3f; // 넉백 속도

    private readonly System.Collections.Generic.HashSet<Enemy> _hit = new();
    private Vector2 _direction;
    private Camera _camera;

    // cast는 시전 정보, direction은 발사 방향, size는 레벨별 크기 배율, camera는 화면 이탈 판정용이다.
    // 발사 시 크기에 맞춰 충돌 반경과 이동 거리당 회전량을 결정한다.
    public void Launch(SkillCast cast, Vector2 direction, float size, Camera camera)
    {
        // radius는 범위 보너스를 반영한 월드 반경이다. 큰 돌도 회전이 잘 보이도록 기준 반경을 제한한다.
        float radius = 0.45f * size * cast.Area;
        Begin(cast, radius, 8f * cast.Duration, _stone);

        // 매 프레임 원래 배율과 색에서 계산해 크기나 투명도가 누적되지 않게 한다.
        _stoneOrigin = _stone.transform.localPosition;
        _shadowScale = _contactShadow.transform.localScale;
        _shadowColor = _contactShadow.color;

        // 좌우 진행 방향에 맞춰 회전 부호를 정하고 화면 이탈 검사에 쓸 카메라를 보관한다.
        _degreesPerUnit = -Mathf.Sign(direction.x) * Mathf.Rad2Deg * _spin / Mathf.Min(radius, 0.6f);
        _direction = direction;
        _camera = camera;
    }

    // collider가 나무 줄기인 경우에만 바위의 관통을 중단한다.
    protected override bool IsBlockedBy(Collider2D collider) => Cast.Spawner.IsTreeTrunk(collider);

    // time은 발사 후 경과 시간(초)이다. 회전을 갱신하고 다음 월드 위치를 반환한다.
    protected override Vector2 PositionAt(float time)
    {
        // 누적 이동 거리 distance로 다음 중심 next와 본체 회전을 함께 계산해 그림자는 수평으로 유지한다.
        float distance = time * _speed * Cast.Speed;
        Vector2 next = Origin + _direction * distance;
        UpdateRoll(distance * _degreesPerUnit);

        // 카메라가 사라졌거나 화면을 벗어나면 이후 타격을 중단한다.
        if (_camera == null)
        {
            Finish();
            return next;
        }

        Vector3 view = _camera.WorldToViewportPoint(next); // 화면 안에서 x와 y가 0~1인 좌표

        if (view.x < 0f || 
            view.x > 1f || 
            view.y < 0f || 
            view.y > 1f)
        {
            Finish();
        }

        return next;
    }

    // angle은 이동 거리로 구한 회전각(도)이다. 충돌 중심을 유지하고 본체와 접촉 그림자만 움직인다.
    private void UpdateRoll(float angle)
    {
        // 한 바퀴에 두 번 모서리를 넘는 높이를 계산한다. lift는 지름에 대한 비율이다.
        float lift = _rollLift * (0.5f - 0.5f * Mathf.Cos(angle * 2f * Mathf.Deg2Rad));
        _stone.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        _stone.transform.localPosition = _stoneOrigin + Vector3.up * lift;

        // 넓은 바깥 그림자는 고정하고 돌이 들릴수록 접촉부만 작고 옅게 만든다.
        _contactShadow.transform.localScale = _shadowScale * (1f - lift * 4f);
        Color tint = _shadowColor; // 프리팹의 색상을 유지한 현재 접촉 농도
        tint.a *= 1f - lift * 8f;
        _contactShadow.color = tint;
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
