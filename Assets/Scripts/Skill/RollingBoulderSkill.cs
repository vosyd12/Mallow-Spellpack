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

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "바위가 적을 관통하며 밀어냅니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"크기 {GetScale(level):0.##}배{(level == 5 ? " 양방향" : "")}";

    // 시전과 미리보기에 공통으로 사용할 level별 바위의 크기 배율을 계산한다.
    private float GetScale(int level) => 1f + 0.25f * (level - 1);

    // 레벨에 따라 크기가 달라지는 바위를 발사한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _boulderPrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Data.LevelCappedAtFive; // 이번 시전의 1~5단계 효과 레벨
        Vector2 origin = player.transform.position;
        Enemy target = enemySpawner.FindNearestEnemy(origin);
        Camera camera = Camera.main;
        if (target == null || camera == null)
        {
            return false;
        }

        var cast = new SkillCast(player, enemySpawner, Data);
        Vector2 direction = SkillCast.Direction(origin, target.transform.position);
        // 충돌 반경과 본체에 적용할 크기 배율
        float scale = GetScale(level);
        Instantiate(_boulderPrefab, origin, Quaternion.identity).Launch(cast, direction, scale, camera);
        if (level == 5)
        {
            Instantiate(_boulderPrefab, origin, Quaternion.identity).Launch(cast, -direction, scale, camera);
        }

        return true;
    }
}
