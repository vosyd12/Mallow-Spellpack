using UnityEngine;
using System;
using System.Collections.Generic;

// 범위 안의 적을 밀고 바로 뒤에 붙은 범위 밖 일반 적에게 약한 넉백을 전달한다.
public class WindPulseSkill : SkillBehaviour
{
    private const float EffectPrefabRadius = 2f;
    private const float MinimumSecondaryDirectionDot = 0.7f;

    [SerializeField]
    private GameObject _pulsePrefab;

    [SerializeField, Min(0.1f)]
    private float _radius = 2f;

    [SerializeField, Min(0.1f)]
    private float _knockbackSpeed = 8f;

    [SerializeField, Min(0f)]
    private float _knockbackSpeedPerLevel = 2.0f; // 레벨당 넉백 속도 증가량

    [SerializeField, Min(0.01f)]
    private float _knockbackDuration = 0.18f;

    [SerializeField, Range(0f, 1f)]
    private float _secondaryKnockbackRatio = 0.3f; // 직접 넉백 대비 속도 비율

    [SerializeField, Min(0f)]
    private float _secondaryContactGap = 0.15f;    // 몸체 사이 최대 간격(월드 단위)

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "WindPulse",
        _element = Element.Wind,
        _shape = SkillData.SkillShape.Area,
        _coolDown = 6f
    };

    private readonly HashSet<SlimeMotion> _secondaryRecipients = new();

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "주변의 적을 바깥으로 밀어냅니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"넉백 속도 {GetPushSpeed(level):0.##}";

    // 시전과 미리보기에 공통으로 사용할 level별 넉백 기본 속도(월드 단위/초)를 계산한다.
    private float GetPushSpeed(int level) => (_knockbackSpeed + (level - 1) * _knockbackSpeedPerLevel);

    public event Action<Vector2, float> WindPulseCast;

    // 직접 넉백을 적용하고, 성공한 대상의 바로 뒤에 보조 넉백을 전달한다.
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

        int level = Mathf.Clamp(_data._level, 1, Mathf.Max(1, _data._maxLevel));
        // 판정과 이펙트는 같은 반경을 쓰고, 레벨은 넉백 속도에만 반영한다.
        float radius = _radius * (1f + player.PlayerState.AreaBonus);
        float radiusSquared = radius * radius;
        // 넉백 보너스를 반영한 밀어내기 속도
        float knockbackSpeed = GetPushSpeed(level)
            * (1f + player.PlayerState.KnockbackBonus);
        Vector2 origin = player.transform.position;
        IReadOnlyList<Enemy> enemies = enemySpawner.SpawnedEnemies;
        bool pushedAnyEnemy = false;
        _secondaryRecipients.Clear();

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null ||
                !enemy.isActiveAndEnabled ||
                !enemy.CanAct ||
                enemy.EnemyState.IsBoss)
            {
                continue;
            }

            Vector2 offset = (Vector2)enemy.transform.position - origin;
            if (offset.sqrMagnitude > radiusSquared ||
                !enemy.TryGetComponent<SlimeMotion>(out var motion))
            {
                continue;
            }

            // 중심이 겹친 적도 밀려날 수 있도록 방향을 정한다.
            Vector2 direction = offset.sqrMagnitude > 0.0001f
                ? offset.normalized
                : Vector2.right;

            // 실제로 밀려난 적만 바로 뒤의 적에게 보조 넉백을 전달한다.
            if (motion.TryKnockback(direction, knockbackSpeed, _knockbackDuration))
            {
                pushedAnyEnemy = true;
                TryPushEnemyBehind(
                    enemy, enemies, origin, radiusSquared, direction, knockbackSpeed);
            }
        }

        // 밀어낸 적이 없으면 돌풍 연출과 쿨다운을 시작하지 않는다.
        if (!pushedAnyEnemy)
        {
            return false;
        }

        // 실제 스킬 반경에 맞춰 돌풍 이펙트를 생성한다.
        if (_pulsePrefab != null)
        {
            GameObject pulse = Instantiate(
                _pulsePrefab,
                origin,
                Quaternion.identity);

            pulse.transform.localScale *= radius / EffectPrefabRadius;
        }

        // 돌풍에 반응하는 외부 연출에 발동 정보를 전달한다.
        SkillVfx.Current?.Gust(origin, radius, level);
        WindPulseCast?.Invoke(origin, radius);

        return true;
    }

    // 직접 밀린 적 바로 뒤에 붙은 범위 밖 일반 적 중 가장 가까운 한 명을 민다.
    private void TryPushEnemyBehind(
        Enemy source,
        IReadOnlyList<Enemy> enemies,
        Vector2 origin,
        float radiusSquared,
        Vector2 direction,
        float knockbackSpeed)
    {
        // 간접 넉백이 꺼져 있거나 몸체 간격을 확인할 수 없으면 검색하지 않는다.
        if (_secondaryKnockbackRatio <= 0f ||
            !source.TryGetComponent<Collider2D>(out var sourceBody))
        {
            return;
        }

        Vector2 sourcePosition = sourceBody.bounds.center;
        SlimeMotion nearestMotion = null;
        float nearestDistanceSquared = float.PositiveInfinity;

        foreach (Enemy candidate in enemies)
        {
            // 장막 안의 적은 직접 대상으로 처리하고, 보스는 보조 넉백에서도 제외한다.
            if (candidate == null ||
                !candidate.isActiveAndEnabled ||
                !candidate.CanAct ||
                candidate.EnemyState.IsBoss ||
                ((Vector2)candidate.transform.position - origin).sqrMagnitude <= radiusSquared ||
                !candidate.TryGetComponent<Collider2D>(out var candidateBody))
            {
                continue;
            }

            Vector2 offset = (Vector2)candidateBody.bounds.center - sourcePosition;
            float distanceSquared = offset.sqrMagnitude;

            // 진행 방향에서 약 45도 밖에 있거나 현재 후보보다 먼 적은 건너뛴다.
            if (distanceSquared >= nearestDistanceSquared ||
                Vector2.Dot(direction, offset.normalized) < MinimumSecondaryDirectionDot)
            {
                continue;
            }

            ColliderDistance2D gap = sourceBody.Distance(candidateBody);

            // 몸체가 겹치거나 설정한 간격 안에 있는 적만 후보로 삼는다.
            if (!gap.isValid || gap.distance > _secondaryContactGap ||
                !candidate.TryGetComponent<SlimeMotion>(out var candidateMotion))
            {
                continue;
            }

            nearestMotion = candidateMotion;
            nearestDistanceSquared = distanceSquared;
        }

        // 다른 앞줄 적에게 이미 밀렸다면 같은 시전에서 다시 밀지 않는다.
        if (nearestMotion == null || _secondaryRecipients.Contains(nearestMotion))
        {
            return;
        }

        float secondarySpeed = knockbackSpeed * _secondaryKnockbackRatio;

        // 기존 이동 경로에 속도만 줄여 전달한다. 이 넉백에서 추가 전달은 일어나지 않는다.
        if (nearestMotion.TryKnockback(direction, secondarySpeed, _knockbackDuration))
        {
            SkillVfx.Current?.Impact(nearestMotion.transform.position, Element.Wind);
            _secondaryRecipients.Add(nearestMotion);
        }
    }
}
