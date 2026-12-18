using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// 번개가 이어질 대상을 선택해 피해를 적용하고 연결 순서대로 효과를 재생한다.
public class LightningChainSkill : SkillBehaviour
{
    private const float ChainEffectInterval = 0.055f;

    [SerializeField]
    private GameObject _arcPrefab;

    [SerializeField]
    private GameObject _impactPrefab;

    [SerializeField, Min(0.1f)]
    private float _castRange = 6f;

    [SerializeField, Min(0.1f)]
    private float _chainRange = 2.5f;

    [SerializeField, Min(1)]
    private int _maxTargetsAtLevel1 = 2;

    [FormerlySerializedAs("_maxTargets")]
    [SerializeField, Min(1)]
    private int _maxTargetsAtLevel3 = 3; // 기존 씬의 대상 수 설정을 이어받는다.

    [SerializeField, Min(1)]
    private int _maxTargetsAtLevel5 = 4;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "LightningChain",
        _element = Element.Lightning,
        _shape = SkillData.SkillShape.Chain,
        _baseDamage = 15f,
        _coolDown = 4f
    };

    private readonly HashSet<Enemy> _hitEnemies = new HashSet<Enemy>();

    public override SkillData Data => _data;

    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled ||
            player == null ||
            !player.CanAct ||
            player.IsLevelUpCardOpen ||
            enemySpawner == null ||
            _data == null)
        {
            return false;
        }

        float damage = _data.GetDamage();
        if (damage <= 0)
        {
            return false;
        }

        _hitEnemies.Clear();

        // 한 번 발동하는 동안 같은 대상 상한을 사용한다.
        int maxTargets = GetMaxTargets();

        Vector2 origin = player.transform.position;
        float range = _castRange;
        bool playEffects = _arcPrefab != null || _impactPrefab != null;
        // 이미 적중한 대상의 위치를 효과 재생에 사용할 좌표로 보관한다.
        List<(Vector2 From, Vector2 To)> effectLinks = null;

        for (int i = 0; i < maxTargets; i++)
        {
            Enemy target = FindNextTarget(enemySpawner.SpawnedEnemies, origin, range);
            if (target == null)
            {
                break;
            }

            _hitEnemies.Add(target);

            Vector2 hitPosition = target.transform.position;

            // 이전 연쇄 위치에서 현재 피격 지점으로 향하는 방향을 계산한다.
            Vector2 hitDirection = (hitPosition - origin).normalized;

            // 번개 연출을 사용하는 경우 현재 연결 구간을 기록한다.
            if (playEffects)
            {
                effectLinks ??= new List<(Vector2, Vector2)>(maxTargets);
                effectLinks.Add((origin, hitPosition));
            }

            // 연쇄 대상마다 치명타와 상성 배율을 독립적으로 판정한다.
            DamageResult result = PlayerHitDamage.Resolve(
                player,
                target,
                damage,
                _data._element);

            target.TakeDamage(result, hitDirection);

            // 다음 연쇄 공격의 시작 위치와 탐색 범위를 갱신한다.
            origin = hitPosition;
            range = _chainRange;
        }

        // 첫 대상이 없으면 쿨다운을 시작할 필요가 없다.
        if (effectLinks != null)
        {
            StartCoroutine(PlayChainEffects(effectLinks));
        }

        return _hitEnemies.Count > 0;
    }

    // 현재 카드 레벨에 해당하는 연쇄 대상 상한을 반환한다.
    private int GetMaxTargets()
    {
        return _data._level switch
        {
            >= 5 => _maxTargetsAtLevel5,
            >= 3 => _maxTargetsAtLevel3,
            _ => _maxTargetsAtLevel1
        };
    }

    private IEnumerator PlayChainEffects(List<(Vector2 From, Vector2 To)> links)
    {
        for (int i = 0; i < links.Count; i++)
        {
            if (i > 0)
            {
                yield return new WaitForSeconds(ChainEffectInterval);
            }

            var (from, to) = links[i];
            Vector2 direction = to - from;
            if (_arcPrefab != null && direction.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                GameObject arc = Instantiate(_arcPrefab, from, Quaternion.Euler(0f, 0f, angle));
                Vector3 scale = arc.transform.localScale;
                scale.x *= direction.magnitude;
                arc.transform.localScale = scale;
            }

            if (_impactPrefab != null)
            {
                Instantiate(_impactPrefab, to, Quaternion.identity);
            }
        }
    }

    private Enemy FindNextTarget(
        IReadOnlyList<Enemy> enemies,
        Vector2 origin,
        float range)
    {
        Enemy nearest = null;
        float nearestDistanceSquared = range * range;

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null ||
                !enemy.isActiveAndEnabled ||
                !enemy.CanAct ||
                _hitEnemies.Contains(enemy))
            {
                continue;
            }

            Vector2 offset = (Vector2)enemy.transform.position - origin;
            float distanceSquared = offset.sqrMagnitude;

            if (distanceSquared > nearestDistanceSquared)
            {
                continue;
            }

            nearest = enemy;
            nearestDistanceSquared = distanceSquared;
        }

        return nearest;
    }
}