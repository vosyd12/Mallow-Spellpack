using System.Collections.Generic;
using UnityEngine;

// 흔적과 처음 겹친 적들에게 피해를 적용하고 효과를 재생한 뒤 제거된다.
public class PureTrailMark : MonoBehaviour
{
    [SerializeField] private GameObject _impactPrefab;
    [SerializeField, Min(0.1f)] private float _radius = 0.5f;
    [SerializeField, Min(0.1f)] private float _lifetime = 2f;
    [SerializeField] private LayerMask _enemyLayers = ~0;

    private readonly List<Collider2D> _hits = new List<Collider2D>(8);
    private readonly HashSet<Enemy> _targets = new HashSet<Enemy>();

    private ContactFilter2D _filter;
    private Player _owner;
    private float _expiresAt;
    private float _damage;
    private Element _element;

    public void Initialize(Player owner, float damage, Element element)
    {
        _owner = owner;
        _damage = damage;
        _element = element;
        _expiresAt = Time.time + _lifetime;

        _filter = new ContactFilter2D { useTriggers = true };
        _filter.SetLayerMask(_enemyLayers);
    }

    private void FixedUpdate()
    {
        if (_owner == null || !_owner.isActiveAndEnabled ||
            !_owner.CanAct || Time.time >= _expiresAt)
        {
            Destroy(gameObject);
            return;
        }

        _hits.Clear();
        Physics2D.OverlapCircle(transform.position, _radius, _filter, _hits);

        foreach (Collider2D hit in _hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && enemy.isActiveAndEnabled && enemy.CanAct)
            {
                _targets.Add(enemy);
            }
        }

        if (_targets.Count == 0)
        {
            return;
        }

        // Destroy가 처리되기 전에도 폭발 판정이 다시 실행되지 않게 한다.
        enabled = false;

        foreach (Enemy enemy in _targets)
        {
            // 발자국 중심에서 피격 대상 방향으로 반동 방향을 계산한다.
            Vector2 hitDirection =
                (enemy.transform.position - transform.position).normalized;

            // 무속성 스킬은 기존 피해 보너스와 치명타를 적용한다.
            DamageResult result = PlayerHitDamage.Resolve(
                _owner,
                enemy,
                _damage,
                _element);

            enemy.TakeDamage(result, hitDirection);
        }

        if (_impactPrefab != null)
        {
            Instantiate(_impactPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}