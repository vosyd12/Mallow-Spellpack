using UnityEngine;

// 번지는 불씨 자동 시전
public class SpreadingEmberSkill : SkillBehaviour
{
    [SerializeField] private SpreadingEmber _emberPrefab;
    [SerializeField] private LineRenderer _trace;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "SpreadingEmber",
        _element = Element.Fire,
        _shape = SkillData.SkillShape.Projectile,
        _baseDamage = 16f,
        _coolDown = 4f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "불씨로 적을 처치하면 연쇄 폭발합니다.";

    // 최초 공격 대상을 탐색하고 불씨를 발사한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _emberPrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        Vector2 origin = player.transform.position;
        Enemy target = enemySpawner.FindNearestEnemy(origin);
        if (target == null)
        {
            return false;
        }

        var cast = new SkillCast(player, enemySpawner, Data, _trace);
        Instantiate(_emberPrefab, origin, Quaternion.identity)
            .Launch(cast, SkillCast.Direction(origin, target.transform.position));

        return true;
    }
}
