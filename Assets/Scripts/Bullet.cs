using System;
using UnityEngine;
using UnityEngine.Pool;

// 시전 시 지정된 적을 추적하고, 그 적과 접촉했을 때 피해를 한 번 적용한다.
public class Bullet : MonoBehaviour
{
    [SerializeField] private float _speed = 8f;
    [SerializeField] private float _lifeTime = 5f;

    [SerializeField]
    private ParticleSystem _hitEffectPrefab;

    private Enemy _target;
    private Rigidbody2D _rd;
    private float _damage;
    private float _flightSpeed;
    private Player _owner;
    private Element? _element;
    private Action<Vector2> _onHit;
    private bool _hasHit;

    private ObjectPool<Bullet> _pool; // 이 탄환을 발사한 프리팹 전용 풀
    private TrailRenderer[] _trails; // 재사용할 때 이전 비행 궤적을 지울 대상

    // 최초 생성 때만 물리 컴포넌트와 자식 궤적을 수집한다.
    private void Awake()
    {
        _rd = GetComponent<Rigidbody2D>();
        _trails = GetComponentsInChildren<TrailRenderer>(true);
    }

    // 생성 함수가 prefab만 한 번 기억하도록 분리해 발사할 때마다 위치를 캡처하지 않는다.
    private static ObjectPool<Bullet> CreatePool(Bullet prefab)
    {
        return new ObjectPool<Bullet>(
            () => Instantiate(prefab),
            actionOnDestroy: item =>
            {
                // 플레이 종료 시 씬이 먼저 제거됐으면 Unity의 풀 초기화에서 다시 파괴하지 않는다.
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            },
            maxSize: 16);
    }

    // pool은 발사자별 보관소, prefab은 생성 원본, position은 월드 발사 위치다.
    // 비어 있을 때만 새 탄환을 만들고 반환된 탄환은 최대 16개까지 대기시킨다.
    internal static Bullet Rent(ref ObjectPool<Bullet> pool, Bullet prefab, Vector3 position)
    {
        pool ??= CreatePool(prefab);
        Bullet bullet = pool.Get(); // 이번 공격이 초기화할 탄환
        bullet._pool = pool;
        bullet.transform.SetPositionAndRotation(position, Quaternion.identity);
        bullet.gameObject.SetActive(true);
        bullet._rd.position = position;
        bullet._rd.linearVelocity = Vector2.zero;
        bullet._rd.angularVelocity = 0f;
        foreach (TrailRenderer trail in bullet._trails) // 직전 발사 지점과 연결되지 않게 한다.
        {
            trail.Clear();
        }
        return bullet;
    }

    // 시전 정보와 적중했을 때 실행할 스킬 동작을 저장한다.
    // target은 지정한 적, damage는 기본 피해량, owner는 발사자다.
    // element와 onHit은 스킬의 속성과 적중 후 콜백이며 일반 공격에서는 비워 둔다.
    public void Initialize(
        Enemy target, float damage, Player owner,
        Element? element = null, Action<Vector2> onHit = null)
    {
        _hasHit = false;
        _target = target;
        _owner = owner;
        _element = element;
        _damage = damage;
        _flightSpeed = _speed * (1f + owner.PlayerState.ProjectileSpeedBonus);
        _onHit = onHit;

        // 발사 시점부터 게임 시간으로 수명을 잰다. 조기 반환 시 예약도 해제한다.
        Invoke(nameof(Release), _lifeTime);
    }

    // 적중, 표적 소멸, 수명 종료, 구역 정리 중 처음 도착한 요청만 처리한다.
    internal void Release()
    {
        if (!gameObject.activeSelf)
        {
            return;
        }

        // 이전 타깃이나 물방울의 후속 스킬이 다음 발사에 남지 않게 한다.
        CancelInvoke(nameof(Release));
        _hasHit = true;
        _target = null;
        _owner = null;
        _onHit = null;
        if (_element.HasValue)
        {
            SkillVfx.Current?.DetachShot(transform);
        }
        _element = null;
        gameObject.SetActive(false);

        // 풀을 통하지 않고 별도로 배치된 탄환은 직접 제거한다.
        if (_pool == null)
        {
            Destroy(gameObject);
            return;
        }
        _pool.Release(this);
    }

    // 표적이 사라지면 탄환을 회수하고, 생존 중에는 기존 유도 속도로 이동한다.
    private void FixedUpdate()
    {
        if (_hasHit) return;

        if(_target == null || 
            !_target.isActiveAndEnabled ||
            _target.IsDead)
        {
            Release();
            return;
        }

        Vector2 direction = (Vector2)_target.transform.position - _rd.position; // 탄환에서 표적까지의 변위

        _rd.linearVelocity = direction.normalized * _flightSpeed;
    }

    // other가 지정한 대상이면 타격 연출, 피해 판정과 스킬 후속 동작을 한 번 실행한다.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hasHit || _target == null) return;

        Enemy enemy = other.GetComponent<Enemy>(); // 접촉한 적

        if (enemy != _target || !enemy.CanAct) return;

        _hasHit = true;

        // 투사체가 정지하기 전에 충돌 직전의 진행 방향을 보관한다.
        Vector2 hitDirection = _rd.linearVelocity.normalized; // 반동 방향
        Vector2 hitPosition = other.ClosestPoint(_rd.position); // 적중 효과 위치

        _rd.linearVelocity = Vector2.zero;

        if (_hitEffectPrefab != null && 
            enemy.CanAct && 
            _damage > 0)
        {
            Instantiate(
                _hitEffectPrefab, 
                transform.position, 
                Quaternion.identity);
        }

        // 같은 탄환을 사용하는 물방울은 자체 적중 볼륨이 있으므로 일반 공격만 보정한다.
        if (!_element.HasValue && _damage > 0)
            SkillVfx.Current?.BasicHit(hitPosition);

        // 실제 투사체의 진행 방향을 피격 반동에 사용한다.
        enemy.TakePlayerHit(_owner, _damage, hitDirection, _element);

        // 유효한 피해 처리 뒤에 적중 위치를 시전 스킬에 한 번 전달한다.
        _onHit?.Invoke(hitPosition);
        Release();
    }
}
