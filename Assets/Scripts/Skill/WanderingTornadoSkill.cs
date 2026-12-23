using UnityEngine;

// 떠도는 회오리 자동 시전
public class WanderingTornadoSkill : SkillBehaviour
{
    [SerializeField] private WanderingTornado _tornadoPrefab;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "WanderingTornado",
        _element = Element.Wind,
        _shape = SkillData.SkillShape.Area,
        _baseDamage = 9f,
        _coolDown = 6f
    };

    public override SkillData Data => _data;

    // 발동 위치를 기준으로 바깥으로 퍼지는 회오리를 생성한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _tornadoPrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Mathf.Clamp(Data._level, 1, 5);
        var cast = new SkillCast(player, enemySpawner, Data);
        int count = 1 + (level - 1) / 2;
        for (int i = 0; i < count; i++)
        {
            Instantiate(_tornadoPrefab, player.transform.position, Quaternion.identity)
                .Launch(cast, 2f * Mathf.PI * i / count, 1f + 0.5f * level);
        }

        return true;
    }
}
