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

    private readonly HashSet<SlimeMotion> _secondaryRecipients = new(); // 이번 시전에서 보조 넉백을 이미 받은 적
    private readonly List<(Collider2D body, Bounds bounds)> _outsideBodies = new(); // 반경 밖 후보를 한 시전 안에서 등록 순서대로 공유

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
        // 밀어내기는 기본 피해가 0이어도 발동할 수 있다.
        if (!isActiveAndEnabled || !SkillCast.CanStart(player, enemySpawner, _data))
        {
            return false;
        }

        int level = _data.Level; // 설정 상한을 적용한 이번 시전의 효과 레벨
        // 판정과 이펙트는 같은 반경을 쓰고, 레벨은 넉백 속도에만 반영한다.
        float radius = _radius * (1f + player.PlayerState.AreaBonus);
        float radiusSquared = radius * radius;
        // 넉백 보너스를 반영한 밀어내기 속도
        float knockbackSpeed = GetPushSpeed(level)
            * (1f + player.PlayerState.KnockbackBonus);
        Vector2 origin = player.transform.position;
        IReadOnlyList<Enemy> enemies = enemySpawner.SpawnedEnemies; // 이번 시전의 등록 순서
        bool pushedAnyEnemy = false; // 하나라도 직접 밀어야 효과와 쿨다운을 시작한다.
        _secondaryRecipients.Clear();
        _outsideBodies.Clear();

        for (int i = 0; i < enemies.Count; i++) // i는 직접 밀기 후보의 등록 순서
        {
            Enemy enemy = enemies[i]; // 현재 장막 안에 있는지 확인할 적
            if (!CanPush(enemy))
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
                // TryKnockback은 속도만 예약하고 위치는 다음 물리 갱신에서 바뀐다.
                // 첫 성공 시 반경 밖 후보를 모아 나머지 직접 타격에도 같은 순서로 사용한다.
                if (!pushedAnyEnemy && _secondaryKnockbackRatio > 0f)
                {
                    CollectOutsideBodies(enemies, origin, radiusSquared);
                }

                pushedAnyEnemy = true;
                TryPushEnemyBehind(enemy, direction, knockbackSpeed);
            }
        }

        // 다음 시전까지 적의 충돌체 참조를 붙잡지 않는다.
        _outsideBodies.Clear();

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

    // 직접·보조 밀기 모두 행동할 수 있는 일반 적 enemy만 대상으로 삼는다.
    private static bool CanPush(Enemy enemy)
    {
        return enemy != null && enemy.isActiveAndEnabled && enemy.CanAct && !enemy.EnemyState.IsBoss;
    }

    // enemies에서 origin 중심의 장막 밖에 있는 몸체를 모은다. radiusSquared는 월드 반경의 제곱이다.
    private void CollectOutsideBodies(IReadOnlyList<Enemy> enemies, Vector2 origin, float radiusSquared)
    {
        for (int i = 0; i < enemies.Count; i++) // i는 동률 판정에 쓰이는 원래 등록 순서
        {
            Enemy candidate = enemies[i]; // 보조로 밀릴 수 있는 적
            if (!CanPush(candidate) ||
                ((Vector2)candidate.transform.position - origin).sqrMagnitude <= radiusSquared)
            {
                continue;
            }

            // 몸체 body는 앞줄 적과의 실제 간격을 검사할 때 사용한다.
            if (candidate.TryGetComponent<Collider2D>(out var body))
            {
                _outsideBodies.Add((body, body.bounds));
            }
        }
    }

    // 직접 밀린 source의 진행 방향 direction에서 가장 가까운 한 명에게 knockbackSpeed의 일부를 전달한다.
    private void TryPushEnemyBehind(Enemy source, Vector2 direction, float knockbackSpeed)
    {
        // sourceBody는 방향과 접촉 간격을 재는 기준 몸체다.
        if (_outsideBodies.Count == 0 || !source.TryGetComponent<Collider2D>(out var sourceBody))
        {
            return;
        }

        Bounds sourceBounds = sourceBody.bounds; // 같은 시전 안에서 변하지 않는 직접 대상의 월드 경계
        Vector2 sourcePosition = sourceBounds.center; // 직접 밀린 적의 몸체 중심
        SlimeMotion nearestMotion = null; // 보조 넉백을 전달할 가장 가까운 이동 컴포넌트
        float nearestDistanceSquared = float.PositiveInfinity; // 현재 후보까지의 거리 제곱

        foreach (var (candidateBody, bounds) in _outsideBodies) // 등록 순서대로 확인할 장막 밖 몸체
        {
            // 각 축의 경계 간격이 허용값을 넘으면 실제 표면도 닿을 수 없다.
            // 겹침 깊이를 요구하는 음수 설정은 기존의 정밀 판정에 맡긴다.
            Vector2 offset = (Vector2)bounds.center - sourcePosition; // 두 중심 사이의 변위
            if (_secondaryContactGap >= 0f &&
                (Mathf.Abs(offset.x) > sourceBounds.extents.x + bounds.extents.x + _secondaryContactGap ||
                 Mathf.Abs(offset.y) > sourceBounds.extents.y + bounds.extents.y + _secondaryContactGap))
            {
                continue;
            }

            float distanceSquared = offset.sqrMagnitude; // 방향 검사 전 비교할 거리 제곱

            // 진행 방향에서 약 45도 밖에 있거나 현재 후보보다 먼 적은 건너뛴다.
            if (distanceSquared >= nearestDistanceSquared ||
                Vector2.Dot(direction, offset.normalized) < MinimumSecondaryDirectionDot)
            {
                continue;
            }

            ColliderDistance2D gap = sourceBody.Distance(candidateBody); // 두 충돌체의 표면 간격

            // 몸체가 겹치거나 설정한 간격 안에 있는 적만 후보로 삼는다.
            if (!gap.isValid || gap.distance > _secondaryContactGap ||
                !candidateBody.TryGetComponent<SlimeMotion>(out var candidateMotion))
            {
                continue;
            }

            // candidateMotion은 방향과 간격 조건까지 통과한 적의 이동 컴포넌트다.
            nearestMotion = candidateMotion;
            nearestDistanceSquared = distanceSquared;
        }

        // 다른 앞줄 적에게 이미 밀렸다면 같은 시전에서 다시 밀지 않는다.
        if (nearestMotion == null || _secondaryRecipients.Contains(nearestMotion))
        {
            return;
        }

        float secondarySpeed = knockbackSpeed * _secondaryKnockbackRatio; // 보조 이동 속도(월드 단위/초)

        // 기존 이동 경로에 속도만 줄여 전달한다. 이 넉백에서 추가 전달은 일어나지 않는다.
        if (nearestMotion.TryKnockback(direction, secondarySpeed, _knockbackDuration))
        {
            SkillVfx.Current?.Impact(nearestMotion.transform.position, Element.Wind);
            _secondaryRecipients.Add(nearestMotion);
        }
    }
}
