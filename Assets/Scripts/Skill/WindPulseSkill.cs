using UnityEngine;
using System;

// 범위 내 일반 적을 밀어내고 넉백이 적용됐을 때 돌풍 효과를 표시한다.
public class WindPulseSkill : SkillBehaviour
{
    private const float EffectPrefabRadius = 2f;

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

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "WindPulse",
        _element = Element.Wind,
        _shape = SkillData.SkillShape.Area,
        _coolDown = 6f
    };

    public override SkillData Data => _data;

    public event Action<Vector2, float> WindPulseCast;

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
        float radius = _radius;
        float radiusSquared = radius * radius;
        float knockbackSpeed = _knockbackSpeed + (level - 1) * _knockbackSpeedPerLevel;
        Vector2 origin = player.transform.position;
        bool pushedAnyEnemy = false;

        foreach (Enemy enemy in enemySpawner.SpawnedEnemies)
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

            if (motion.TryKnockback(direction, knockbackSpeed, _knockbackDuration))
            {
                pushedAnyEnemy = true;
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
        WindPulseCast?.Invoke(origin, radius);

        return true;
    }
}