using UnityEngine;

// 떠다니는 비눗방울 자동 시전
public class FloatingBubbleSkill : SkillBehaviour
{
    [SerializeField] private FloatingBubble _bubblePrefab;
    [SerializeField] private LineRenderer _trace;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "FloatingBubble",
        _element = Element.Water,
        _shape = SkillData.SkillShape.Projectile,
        _baseDamage = 9f,
        _coolDown = 6f
    };

    public override SkillData Data => _data;

    // 크기가 다른 방울을 여러 방향으로 생성한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _bubblePrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Mathf.Clamp(Data._level, 1, 5);
        var cast = new SkillCast(player, enemySpawner, Data, _trace);
        int count = level == 5 ? 12 : 2 * level + 1;
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float angle = start + 360f * i / count;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            Instantiate(_bubblePrefab, player.transform.position, Quaternion.identity)
                .Launch(cast, direction, Random.Range(0.7f, 1.3f));
        }

        return true;
    }
}
