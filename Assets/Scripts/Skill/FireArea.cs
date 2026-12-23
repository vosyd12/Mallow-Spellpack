using System.Collections.Generic;
using UnityEngine;

// 장판의 수명과 피해 주기를 관리하고 같은 피해 시점에 적마다 한 번만 적중시킨다.
public class FireArea : MonoBehaviour
{
    [SerializeField]
    private LayerMask _enemyLayers = ~0;

    [SerializeField, Min(0.1f)]
    private float _visualReferenceRadius = 1.5f; // 장판 원과 테두리의 제작 기준 반경

    private readonly List<Collider2D> _hits =
        new List<Collider2D>(16);

    private readonly HashSet<Enemy> _damagedEnemies =
        new HashSet<Enemy>();

    private ContactFilter2D _filter;

    private Player _owner;
    private float _damage;
    private Element _element;
    private float _radius;
    private float _damageInterval;
    private float _expireTime;
    private float _nextDamageTime;
    private bool _isInitialized;

    public void Initialize(
        Player owner,
        float damage,
        Element element,
        float radius,
        float duration,
        float damageInterval, int level = 1)
    {
        if (owner == null || !owner.CanAct || damage <= 0)
        {
            Destroy(gameObject);
            return;
        }

        _owner = owner;
        _damage = damage;
        _element = element;
        _radius = Mathf.Max(0.1f, radius);

        // 자식 애니메이션의 배율을 보존하면서 장판의 외형을 피해 반경에 맞춘다.
        float visualScale = _radius / Mathf.Max(0.1f, _visualReferenceRadius);
        Vector3 scale = transform.localScale;
        scale.x *= visualScale;
        scale.y *= visualScale;
        transform.localScale = scale;

        _damageInterval = Mathf.Max(0.05f, damageInterval);

        _expireTime =
            Time.time + Mathf.Max(0.1f, duration);

        _nextDamageTime = Time.time;
        SkillVfx.Current?.Flame(transform, _radius, duration, level);

        _filter = new ContactFilter2D
        {
            useTriggers = true
        };

        _filter.SetLayerMask(_enemyLayers);

        _isInitialized = true;
    }

    private void FixedUpdate()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_owner == null ||
            !_owner.isActiveAndEnabled ||
            !_owner.CanAct ||
            Time.time >= _expireTime)
        {
            _isInitialized = false;
            Destroy(gameObject);
            return;
        }

        if (Time.time < _nextDamageTime)
        {
            return;
        }

        _nextDamageTime =
            Time.time + _damageInterval;

        SkillVfx.Current?.Heat(transform.position, _radius);
        ApplyDamage();
    }

    private void ApplyDamage()
    {
        _hits.Clear();
        _damagedEnemies.Clear();

        Physics2D.OverlapCircle(
            (Vector2)transform.position,
            _radius,
            _filter,
            _hits);

        foreach (Collider2D hit in _hits)
        {
            if (hit == null)
            {
                continue;
            }

            Enemy enemy = hit.GetComponentInParent<Enemy>();

            if (enemy == null ||
                !enemy.isActiveAndEnabled ||
                !enemy.CanAct ||
                !_damagedEnemies.Add(enemy))
            {
                continue;
            }

            // 장판 중심에서 피격 대상 방향으로 반동 방향을 계산한다.
            Vector2 hitDirection =
                (enemy.transform.position - transform.position).normalized;

            // 범위 안의 적마다 치명타와 속성 상성을 독립적으로 계산한다.
            enemy.TakePlayerHit(_owner, _damage, hitDirection, _element);
        }
    }
}
