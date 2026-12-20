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

    public float GetDamageMultiplier()
    {
        int maxLevel = Mathf.Max(1, _maxLevel);
        int level = Mathf.Clamp(_level, 1, maxLevel);

        return 1f +
            (level - 1) * Mathf.Max(0f, _damagePerLevel);
    }

    public float GetDamage()
    {
        float baseDamage = Mathf.Max(0f, _baseDamage);

        return
            baseDamage * GetDamageMultiplier();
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
