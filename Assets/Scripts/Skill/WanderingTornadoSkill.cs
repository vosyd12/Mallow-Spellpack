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
        _coolDown = 5f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "회오리가 나선형으로 퍼져 나갑니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"회오리 {GetCount(level)}개";

    // 시전과 미리보기에 공통으로 사용할 level별 생성할 회오리 수를 계산한다.
    private int GetCount(int level) => 1 + (level - 1) / 2;

    // 발동 위치를 기준으로 바깥으로 퍼지는 회오리를 생성한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || 
            _tornadoPrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Data.LevelCappedAtFive; // 이번 시전의 1~5단계 효과 레벨
        var cast = new SkillCast(player, enemySpawner, Data);
        // 동시에 발사할 회오리 수
        int count = GetCount(level);

        for (int i = 0; i < count; i++)
        {
            Instantiate(_tornadoPrefab, player.transform.position, Quaternion.identity)
                .Launch(cast, 2f * Mathf.PI * i / count, 1f + 0.5f * level);
        }

        return true;
    }
}
