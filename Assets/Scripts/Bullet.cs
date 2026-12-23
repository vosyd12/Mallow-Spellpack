using System;
using UnityEngine;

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

    private void Awake()
    {
        _rd = GetComponent<Rigidbody2D>();
    }

    // 시전 정보와 적중했을 때 실행할 스킬 동작을 저장한다.
    public void Initialize(
        Enemy target, float damage, Player owner,
        Element? element = null, Action<Vector2> onHit = null)
    {
        _target = target;
        _owner = owner;
        _element = element;
        _damage = damage;
        _flightSpeed = _speed * (1f + owner.PlayerState.ProjectileSpeedBonus);
        _onHit = onHit;

        Destroy(gameObject, _lifeTime);
    }

    private void FixedUpdate()
    {
        if (_hasHit) return;

        if(_target == null || 
            !_target.isActiveAndEnabled ||
            _target.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 direction = (Vector2)_target.transform.position - _rd.position;

        _rd.linearVelocity = direction.normalized * _flightSpeed;
    }

    // other가 지정한 대상이면 타격 연출, 피해 판정과 스킬 후속 동작을 한 번 실행한다.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hasHit || _target == null) return;

        Enemy enemy = other.GetComponent<Enemy>();

        if (enemy != _target || !enemy.CanAct) return;

        _hasHit = true;

        // 투사체가 정지하기 전에 충돌 직전의 진행 방향을 보관한다.
        Vector2 hitDirection = _rd.linearVelocity.normalized;
        Vector2 hitPosition = other.ClosestPoint(_rd.position);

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
        Destroy(gameObject);
    }
}
