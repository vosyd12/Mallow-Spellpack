using System.Collections.Generic;
using UnityEngine;

// 함정 하나의 수명과 접촉 시 한 번 발생하는 폭발을 관리한다.
public class PureTrap : MonoBehaviour
{
    [SerializeField] private GameObject _impactPrefab;
    [SerializeField, Min(0.1f)] private float _impactLifetime = 0.4f; // 타격 효과 수명(초)

    [SerializeField, Min(0.1f)] private float _radius = 0.5f;      // 접촉 반경(월드 단위)
    [SerializeField, Min(0.1f)] private float _blastRadius = 0.8f; // 폭발 반경(월드 단위)
    [SerializeField, Min(0.1f)] private float _lifetime = 3f;      // 미발동 수명(초)
    [SerializeField] private LayerMask _enemyLayers = ~0;

    private readonly List<Collider2D> _hits = new List<Collider2D>(8);
    private readonly HashSet<Enemy> _damagedEnemies = new HashSet<Enemy>();

    private Player _owner;
    private float _expiresAt;
    private float _blastScale;
    private float _damage;
    private Element _element;

    // 시전 시점의 피해와 속성을 받아 함정의 만료 시간을 설정한다.
    public void Initialize(Player owner, float damage, Element element, int level = 1)
    {
        _owner = owner;
        _damage = damage;
        _element = element;
        // 함정을 밟는 조건은 유지하고 폭발 판정과 연출을 함께 키운다.
        _blastScale = 1f + owner.PlayerState.AreaBonus;
        _expiresAt = Time.time + _lifetime * (1f + owner.PlayerState.DurationBonus);
        SkillVfx.Current?.Trap(transform, _radius, _expiresAt - Time.time, level);
    }

    // 발동할 때 접촉 반경 안에서 가장 가까운 적 한 명을 찾는다.
    private Enemy FindContactEnemy(Vector2 position)
    {
        _hits.Clear();
        Physics2D.OverlapCircle(position, _radius, CreateEnemyFilter(), _hits);

        Enemy closestEnemy = null;
        float closestDistance = float.PositiveInfinity;

        foreach (Collider2D hit in _hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();

            // 피해를 받을 수 있는 적을 직접 타격 후보로 삼는다.
            if (enemy == null || !enemy.isActiveAndEnabled || !enemy.CanAct)
            {
                continue;
            }

            float distance = ((Vector2)enemy.transform.position - position)
                .sqrMagnitude;

            // 여러 적이 동시에 닿으면 함정 중심에 더 가까운 적을 고른다.
            if (distance < closestDistance)
            {
                closestEnemy = enemy;
                closestDistance = distance;
            }
        }

        return closestEnemy;
    }

    // 수명이 끝나면 제거하고, 적이 닿으면 직접 피해와 폭발 피해를 처리한다.
    private void FixedUpdate()
    {
        // 소유자가 행동할 수 없거나 수명이 끝나면 타격 효과 없이 제거한다.
        if (_owner == null || !_owner.isActiveAndEnabled ||
            !_owner.CanAct || Time.time >= _expiresAt)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 center = transform.position;
        Enemy directTarget = FindContactEnemy(center);

        // 접촉한 적이 없으면 다음 물리 프레임까지 기다린다.
        if (directTarget == null)
        {
            return;
        }

        // 제거가 완료되기 전에 폭발이 다시 실행되지 않도록 판정을 끈다.
        enabled = false;
        SkillVfx.Current?.Detonate(center, _blastRadius * _blastScale);
        _damagedEnemies.Add(directTarget);
        ApplyHit(directTarget, center, _damage);

        _hits.Clear();
        Physics2D.OverlapCircle(center, _blastRadius * _blastScale, CreateEnemyFilter(), _hits);
        float splashDamage = _damage * 0.5f;

        foreach (Collider2D hit in _hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();

            // 직접 맞은 적과 이미 폭발 피해를 받은 적은 다시 처리하지 않는다.
            if (enemy == null || !enemy.isActiveAndEnabled || !enemy.CanAct ||
                !_damagedEnemies.Add(enemy))
            {
                continue;
            }

            ApplyHit(enemy, center, splashDamage);
        }

        // 타격 효과가 연결되어 있으면 함정과 별도로 생성해 끝까지 재생한다.
        if (_impactPrefab != null)
        {
            GameObject impact = Instantiate(
                _impactPrefab, transform.position, Quaternion.identity);
            impact.transform.localScale *= _blastScale;
            Destroy(impact, _impactLifetime);
        }

        Destroy(gameObject);
    }

    // 접촉 검사와 폭발 범위 검사에 같은 적 레이어를 적용한다.
    private ContactFilter2D CreateEnemyFilter()
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(_enemyLayers);
        return filter;
    }

    // 대상별 피해 보정과 최종 절삭을 기존 전투 계산에 맡긴다.
    private void ApplyHit(Enemy enemy, Vector2 center, float baseDamage)
    {
        Vector2 direction = ((Vector2)enemy.transform.position - center).normalized;
        enemy.TakePlayerHit(_owner, baseDamage, direction, _element);
    }
}
