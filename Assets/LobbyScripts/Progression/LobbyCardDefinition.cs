using System;
using UnityEngine;

public enum LobbyCardEffect
{
    SkillDamage = 0,
    CriticalChance = 1,
    CriticalDamage = 2,
    ElementDamage = 3,
    CooldownReduction = 4,
    AreaOfEffect = 5,
    EffectDuration = 6,
    ProjectileSpeed = 7,
    PickupRadius = 8,
    ExperienceGain = 9,
    KnockbackPower = 10,
    ScoreMultiplier = 11
}

[Serializable]
public struct LobbyCardInfo
{
    // 보유 카드와 장착 슬롯에서 이 카드를 찾을 때 쓰는 고유 ID다.
    public string Id;
    public string DisplayName;
    public Sprite Icon;
    public LobbyCardEffect Effect;

    // Effect가 ElementDamage일 때 적용할 속성이다.
    public Element Element;

    // 0.01은 레벨당 증가량의 비율 1%를 뜻한다.
    [Min(0f)]
    public float BonusPerLevel;

    // 감소량도 양수로 저장하므로 뽑기와 보유 목록에서만 부호를 구분한다.
    public string FormatBonus(int level)
    {
        string sign = Effect == LobbyCardEffect.CooldownReduction ? "-" : "+";
        return $"{sign}{BonusPerLevel * level:0.##%}";
    }
}

[CreateAssetMenu(menuName = "Lobby/Card Definition")]
public class LobbyCardDefinition : ScriptableObject
{
    [SerializeField]
    private LobbyCardInfo _info = new LobbyCardInfo
    {
        BonusPerLevel = 0.01f
    };

    public LobbyCardInfo Info => _info;
}
