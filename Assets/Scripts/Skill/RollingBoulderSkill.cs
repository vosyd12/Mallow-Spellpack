using UnityEngine;

// 구르는 바위 자동 시전
public class RollingBoulderSkill : SkillBehaviour
{
    [SerializeField] private RollingBoulder _boulderPrefab;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "RollingBoulder",
        _element = Element.Earth,
        _shape = SkillData.SkillShape.Projectile,
        _baseDamage = 19f,
        _coolDown = 5f
    };

    public override SkillData Data => _data;

    // 레벨에 따라 크기가 달라지는 바위를 발사한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _boulderPrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Mathf.Clamp(Data._level, 1, 5);
        Vector2 origin = player.transform.position;
        Enemy target = enemySpawner.FindNearestEnemy(origin);
        Camera camera = Camera.main;
        if (target == null || camera == null)
        {
            return false;
        }

        var cast = new SkillCast(player, enemySpawner, Data);
        Vector2 direction = SkillCast.Direction(origin, target.transform.position);
        float scale = 1f + 0.25f * (level - 1);
        Instantiate(_boulderPrefab, origin, Quaternion.identity).Launch(cast, direction, scale, camera);
        if (level == 5)
        {
            Instantiate(_boulderPrefab, origin, Quaternion.identity).Launch(cast, -direction, scale, camera);
        }

        return true;
    }
}
