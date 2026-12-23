using UnityEngine;

// 스킬 레벨로 보호막의 최대 흡수량을 계산해 플레이어에게 부여한다.
public class EarthShieldSkill : SkillBehaviour
{
    [SerializeField, Min(0.1f)]
    private float _baseDuration = 2f;  // 모든 레벨에서 쓰는 지속시간(초)

    [SerializeField, Min(1)]
    private int _baseAbsorption = 5;    // Lv.1 최대 흡수량

    [SerializeField, Min(0)]
    private int _absorptionPerLevel = 5; // 레벨당 흡수량 증가

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "EarthShield",
        _element = Element.Earth,
        _shape = SkillData.SkillShape.Shield,
        _coolDown = 8f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "보호막으로 받는 피해를 막습니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"피해 흡수 {GetAbsorption(level)}";

    // 시전과 미리보기에 공통으로 사용할 level별 보호막의 피해 흡수량을 계산한다.
    private int GetAbsorption(int level) => _baseAbsorption + (level - 1) * _absorptionPerLevel;

    // 현재 레벨의 흡수량과 장착 카드로 보정한 지속시간으로 보호막을 발동한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || player == null || _data == null)
        {
            return false;
        }

        // 레벨은 흡수량에만 반영하고 지속시간은 Lv.1 값을 사용한다.
        int maxLevel = Mathf.Max(1, _data._maxLevel);
        int level = Mathf.Clamp(_data._level, 1, maxLevel);
        // 이번 보호막이 흡수할 피해량
        int absorption = GetAbsorption(level);

        float duration = _baseDuration * (1f + player.PlayerState.DurationBonus);
        if (!player.TryGrantShield(absorption, duration)) return false;
        SkillVfx.Current?.ShieldRank(player.transform.position, level);
        return true;
    }
}