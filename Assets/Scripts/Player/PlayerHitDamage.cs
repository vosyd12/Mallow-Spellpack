using UnityEngine;

// 플레이어의 공격 정보와 피격 대상을 기준으로 최종 피해를 계산한다.
public static class PlayerHitDamage
{
    // 발사 시 기본 공격의 정수 피해를 한 번 뽑는다. 치명타는 적중 시 별도로 적용한다.
    // minimum과 maximum은 강화 전 피해 하한과 상한, attackPower는 로비 공격력이다.
    public static int RollBasicAttack(int minimum, int maximum, int attackPower)
    {
        // 강화 전 범위를 유지하고 공격력 15에서 기본 10~15가 20~30으로 성장한다.
        int lower = minimum + attackPower * 2 / 3; // 공격력의 2/3을 더한 최소 피해
        int upper = Mathf.Max(lower, maximum + attackPower); // 공격력을 전부 더한 최대 피해
        return Random.Range(lower, upper + 1);
    }

    // 스킬의 레벨 증가분을 1레벨 피해에 곱할 배율로 바꾼다.
    // requestedLevel은 계산할 레벨, maxLevel은 상한, growth는 레벨당 증가 비율이다.
    public static float SkillMultiplier(int requestedLevel, int maxLevel, float growth)
    {
        int level = Mathf.Clamp(requestedLevel, 1, Mathf.Max(1, maxLevel)); // 실제 계산에 쓸 유효 레벨
        return 1f + (level - 1) * Mathf.Max(0f, growth);
    }

    // 스킬 레벨별 미리보기와 실제 시전에서 같은 기본 피해를 반환한다.
    // baseDamage는 1레벨 피해, multiplier는 현재 레벨까지의 성장 배율이다.
    public static float SkillBase(float baseDamage, float multiplier)
    {
        return Mathf.Max(0f, baseDamage) * multiplier;
    }

    // 개별 타격마다 피해 보너스, 치명타와 속성 상성을 적용한다.
    // player는 공격자, target은 피격 적, baseDamage는 발사·시전 시 정한 피해다.
    // element가 없으면 기본 공격이며 스킬에는 로비 공격력을 다시 더하지 않는다.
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

        float damage = baseDamage; // 마지막 절삭까지 소수로 유지할 타격 피해
        bool isCritical = false; // 이번 적중에서 치명타 배율을 적용했는지 여부

        var affinity = AffinityType.Normal; // 피해 배율과 숫자 표시용 상성

        // 플레이어의 스킬 보너스와 치명타를 적용한다.
        if (player != null)
        {
            PlayerState stats = player.PlayerState; // 출전 시 반영한 카드 보너스와 치명타 수치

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
        int finalDamage = damage > 0f // 적의 남은 HP로 제한하기 전의 정수 피해
            ? Mathf.Max(1, Mathf.FloorToInt(damage))
            : 0;

        return new DamageResult(
            finalDamage,
            isCritical,
            affinity);
    }
}