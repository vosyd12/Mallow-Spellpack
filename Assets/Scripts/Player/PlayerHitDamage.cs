using UnityEngine;

public static class PlayerHitDamage
{
    // 타격 대상이 확정된 시점에 스킬 보너스와 치명타를 계산한다.
    public static int Resolve(Player player, float baseDamage, Element? element = null)
    {
        if (player == null || baseDamage <= 0f)
        {
            return Mathf.Max(0, Mathf.RoundToInt(baseDamage));
        }

        PlayerState stats = player.PlayerState;
        float damage = baseDamage;
        if (element.HasValue)
        {
            damage *= 1f + stats.SkillDamageBonus;
            damage *= 1f + stats.ElementDamage.GetBonus(element.Value);
        }

        // 장판과 연쇄 공격에서도 호출할 때마다 독립적으로 판정한다.
        if (stats.CriticalChance >= 1f ||
            (stats.CriticalChance > 0f && Random.value < stats.CriticalChance))
        {
            damage *= stats.CriticalMultiplier;
        }

        return Mathf.RoundToInt(damage);
    }
}
