using UnityEngine;

// 화염 참격 자동 시전
public class FlameSlashSkill : SkillBehaviour
{
    [SerializeField] private LineRenderer _trace;
    [SerializeField, Min(0.1f)] private float _range = 3f; // 참격 거리(월드 단위)
    [SerializeField, Range(1f, 180f)] private float _angle = 70f; // Lv.1 각도(도)
    [SerializeField, Min(0f)] private float _push = 6f; // 넉백 속도

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "FlameSlash",
        _element = Element.Fire,
        _shape = SkillData.SkillShape.Area,
        _baseDamage = 18f,
        _coolDown = 3.5f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "전방을 부채꼴로 베어 적을 밀어냅니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"참격 {GetAngle(level):0.#}도";

    // 시전과 미리보기에 공통으로 사용할 level별 부채꼴 각도(도)를 계산한다.
    private float GetAngle(int level) => Mathf.Min(180f, _angle + 20f * (level - 1));

    // 가까운 적 방향으로 전방 부채꼴 범위를 한 번 공격한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Data.LevelCappedAtFive; // 이번 시전의 1~5단계 효과 레벨
        Vector2 origin = player.transform.position;
        Enemy target = enemySpawner.FindNearestEnemy(origin);
        float range = _range * (1f + player.PlayerState.AreaBonus);
        if (target == null || !target.CanAct ||
            ((Vector2)target.transform.position - origin).sqrMagnitude > range * range)
        {
            return false;
        }

        var cast = new SkillCast(player, enemySpawner, Data, _trace);
        Vector2 forward = SkillCast.Direction(origin, target.transform.position);
        // 피해 판정에 사용할 부채꼴 각도(도)
        float angle = GetAngle(level);
        float limit = Mathf.Cos(angle * 0.5f * Mathf.Deg2Rad);
        cast.Arc(origin, range, Vector2.SignedAngle(Vector2.right, forward), angle, new Color(1f, 0.32f, 0.06f));

        // 적 중심이 부채꼴 양쪽 경계 안에 있는지 내적으로 판정한다.
        foreach (Enemy enemy in enemySpawner.SpawnedEnemies)
        {
            if (enemy == null || !enemy.CanAct)
            {
                continue;
            }

            Vector2 offset = (Vector2)enemy.transform.position - origin;
            if (offset.sqrMagnitude <= range * range &&
                (offset.sqrMagnitude < 0.000001f || Vector2.Dot(forward, offset.normalized) >= limit))
            {
                cast.Hit(enemy, offset.sqrMagnitude < 0.000001f ? forward : offset.normalized, _push);
            }
        }

        return true;
    }
}
