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

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "번개가 가까운 적에게 연쇄로 튑니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"{GetChainCount(level)}줄 x 최대 {GetMaxTargets(level)}명";

    // 현재 레벨에 맞춰 한 번의 시전에서 여러 줄의 연쇄 번개를 발동한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        // 행동할 수 없거나 시전에 필요한 참조가 없으면 시전을 보류한다.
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

        // 유효한 피해가 있을 때만 연쇄를 시작한다.
        if (damage <= 0)
        {
            return false;
        }

        // 번개 한 줄의 대상 상한
        int maxTargets = GetMaxTargets(_data._level);
        // 이번 시전의 번개 줄 수
        int chainCount = GetChainCount(_data._level);
        Vector2 castOrigin = player.transform.position;
        bool castAny = false;

        for (int i = 0; i < chainCount; i++)
        {
            // 캐릭터 주변에 첫 대상이 없으면 같은 시전의 나머지 줄도 중단한다.
            if (!TryCastChain(player, enemySpawner, castOrigin, damage, maxTargets))
            {
                break;
            }

            castAny = true;
        }

        return castAny;
    }

    // 캐릭터 위치에서 한 줄을 시작해 피해를 주고 연결 순서대로 연출한다.
    private bool TryCastChain(
        Player player,
        EnemySpawner enemySpawner,
        Vector2 origin,
        float damage,
        int maxTargets)
    {
        // 이 줄 안에서만 타격을 중복 방지한다. 다음 줄은 같은 적을 다시 고를 수 있다.
        _hitEnemies.Clear();

        // 첫 시전 사거리는 유지하고 피격 지점에서 다음 적을 찾는 반경만 늘린다.
        float chainRange = _chainRange * (1f + player.PlayerState.AreaBonus);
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
            target.TakePlayerHit(player, damage, hitDirection, _data._element);

            // 다음 연쇄 공격의 시작 위치와 탐색 범위를 갱신한다.
            origin = hitPosition;
            range = chainRange;
        }

        // 타격 좌표가 기록된 줄은 기존 연출 코루틴으로 재생한다.
        if (effectLinks != null)
        {
            StartCoroutine(PlayChainEffects(effectLinks));
        }

        return _hitEnemies.Count > 0;
    }

    // level에 해당하는 시전당 번개 줄 수를 반환한다.
    private int GetChainCount(int level)
    {
        return level switch
        {
            >= 5 => 3,
            >= 3 => 2,
            _ => 1
        };
    }

    // level에 해당하는 연쇄 대상 상한을 반환한다.
    private int GetMaxTargets(int level)
    {
        return level switch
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
            SkillVfx.Current?.Chain(from, to, _data._level);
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