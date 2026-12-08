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
    private Player _owner;
    private Element? _element;
    private bool _hasHit;

    private void Awake()
    {
        _rd = GetComponent<Rigidbody2D>();
    }

    // 시전한 플레이어와 원본 피해를 보존해 실제 충돌에서 계산한다.
    public void Initialize(Enemy target, float damage, Player owner, Element? element = null)
    {
        _target = target;
        _owner = owner;
        _element = element;
        _damage = damage;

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

        _rd.linearVelocity = direction.normalized * _speed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hasHit || _target == null) return;

        Enemy enemy = other.GetComponent<Enemy>();

        if (enemy != _target || !enemy.CanAct) return;

        _hasHit = true;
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

        enemy.TakeDamage(PlayerHitDamage.Resolve(_owner, _damage, _element));
        Destroy(gameObject);
    }
}