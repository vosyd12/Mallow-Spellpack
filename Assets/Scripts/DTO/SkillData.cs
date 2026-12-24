using System;
using UnityEngine;


[Serializable]
// 카드 표시 정보와 레벨에 따른 스킬 피해·강화 규칙을 담는다.
public class SkillData
{
    public enum SkillShape
    {
        Projectile,
        Area,
        Chain,
        Orbit,
        Shield
    }

    public string _skillId;
    [SerializeField] private string _displayName;
    public Element _element;
    public SkillShape _shape;

    [Min(1)]
    public int _level = 1;

    [Min(1)]
    public int _maxLevel = 5;

    [Min(0f)]
    public float _baseDamage;

    [Min(0f)]
    public float _damagePerLevel = 0.2f;

    [Min(0f)]
    public float _coolDown;

    public Sprite _iconSprite;

    public string DisplayName =>
        string.IsNullOrWhiteSpace(_displayName) ? _skillId : _displayName;

    // 현재 레벨의 배율은 기존 전투 계산에서 사용한다.
    public float GetDamageMultiplier() => GetDamageMultiplier(_level);

    // requestedLevel은 미리보기 또는 실제 시전에서 요청한 레벨이다.
    private float GetDamageMultiplier(int requestedLevel)
    {
        return PlayerHitDamage.SkillMultiplier(requestedLevel, _maxLevel, _damagePerLevel);
    }

    // 전투에서는 현재 레벨 기준의 기본 피해를 사용한다.
    public float GetDamage() => GetDamageAtLevel(_level);

    // level에 해당하는 기본 피해를 로비 보너스와 상성 적용 전에 계산한다.
    public float GetDamageAtLevel(int level)
    {
        return PlayerHitDamage.SkillBase(_baseDamage, GetDamageMultiplier(level));
    }

    public bool CanLevelUp => Mathf.Max(1, _level) < Mathf.Max(1, _maxLevel);

    public bool TryLevelUp()
    {
        if (!CanLevelUp)
        {
            return false;
        }

        _level = Mathf.Max(1, _level) + 1;
        return true;
    }
}
