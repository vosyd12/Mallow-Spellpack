using UnityEngine;

// 플레이어의 공격 정보와 피격 대상을 기준으로 최종 피해를 계산한다.
public static class PlayerHitDamage
{
    // 개별 타격마다 피해 보너스, 치명타와 속성 상성을 적용한다.
    public static DamageResult Resolve(
        Player player,
        Enemy target,
        float baseDamage,
        Element? element = null)
    {
        // 대상이 없거나 원본 피해가 없는 공격은 피해를 발생시키지 않는다.
        if (target == null || 
            baseDamage <= 0f)
        {
            return default;
        }

        float damage = baseDamage;
        bool isCritical = false;

        var affinity = AffinityType.Normal;

        // 플레이어의 스킬 보너스와 치명타를 적용한다.
        if (player != null)
        {
            PlayerState stats = player.PlayerState;

            // 기본 공격을 제외한 스킬에 피해 보너스를 적용한다.
            if (element.HasValue)
            {
                damage *= 1f + stats.SkillDamageBonus;
                damage *= 1f +
                    stats.ElementDamage.GetBonus(element.Value);
            }

            // 장판과 연쇄 공격도 대상별로 독립적인 치명타를 판정한다.
            isCritical =
                stats.CriticalChance >= 1f ||
                (stats.CriticalChance > 0f &&
                 Random.value < stats.CriticalChance);

            // 치명타가 발생한 공격에 배율을 적용한다.
            if (isCritical)
            {
                damage *= stats.CriticalMultiplier;
            }
        }

        // 기본 공격, 무속성 공격, 무속성 적과 보스는 상성을 제외한다.
        if (element.HasValue &&
            element.Value != Element.Pure &&
            target.EnemyState.Element != Element.Pure &&
            !target.EnemyState.IsBoss)
        {
            affinity = ElementAffinity.Resolve(
                element.Value,
                target.EnemyState.Element);

            damage *= ElementAffinity.GetMultiplier(affinity);
        }

        // 유효한 양수 피해는 최종 단계에서 절삭하고 최소 1을 보장한다.
        int finalDamage = damage > 0f
            ? Mathf.Max(1, Mathf.FloorToInt(damage))
            : 0;

        return new DamageResult(
            finalDamage,
            isCritical,
            affinity);
    }
}