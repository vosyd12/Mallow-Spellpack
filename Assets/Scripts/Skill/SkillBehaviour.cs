using UnityEngine;

// 스킬 공통 획득·강화 규칙과 자동 시전 성공 이후의 쿨다운을 관리한다.
public abstract class SkillBehaviour : MonoBehaviour
{
    private float _nextCastTime;

    public abstract SkillData Data { get; }

    // 카드 뒷면에 표시할 동작 설명과 level별 고유 효과를 각 스킬에서 제공한다.
    public virtual string CardDescription => Data.DisplayName;
    protected virtual string CardEffect(int level) => string.Empty;

    // level은 비교할 레벨이다. 피해가 없는 보조 스킬에는 고유 효과만 표시한다.
    public string DescribeLevel(int level)
    {
        string effect = CardEffect(level); // 수량, 범위 등 기본 피해 외에 달라지는 값
        float damage = Data.GetDamageAtLevel(level); // 상성과 보너스 적용 전 피해
        if (damage <= 0f)
        {
            return effect;
        }

        return string.IsNullOrEmpty(effect)
            ? $"기본 피해 {damage:0.##}"
            : $"기본 피해 {damage:0.##}   {effect}";
    }

    public bool IsLearned { get; private set; }
    public float CooldownDuration { get; private set; }
    public float CooldownRemaining => Mathf.Max(0f, _nextCastTime - Time.time);

    // 아직 배우지 않았거나, 배운 뒤 강화할 수 있으면 카드 후보가 된다.
    public bool CanChooseCard =>
        isActiveAndEnabled &&
        Data != null &&
        (!IsLearned || Data.CanLevelUp);

    public bool TryChooseCard()
    {
        if (!CanChooseCard)
        {
            return false;
        }

        if (IsLearned)
        {
            return Data.TryLevelUp();
        }

        // 첫 선택에서 Lv.1로 획득한다.
        Data._level = 1;
        IsLearned = true;
        return true;
    }

    public bool TryAutoCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled ||
            !IsLearned ||
            Data == null ||
            CooldownRemaining > 0f)
        {
            return false;
        }

        // 대상이 없거나 이동 조건을 충족하지 못하면 쿨타임을 소비하지 않는다.
        if (!TryCast(player, enemySpawner))
        {
            return false;
        }

        // 성공한 시전의 쿨다운 길이를 슬롯 표시에도 전달한다.
        float reduction = Mathf.Clamp01(player.PlayerState.CooldownReduction);
        CooldownDuration = Mathf.Max(0f, Data._coolDown * (1f - reduction));
        _nextCastTime = Time.time + CooldownDuration;
        return true;
    }

    // player와 선택된 target 사이의 거리가 range(월드 단위) 이내이면 기본 피해 damage를 구한다.
    protected bool TryGetRangedDamage(Player player, Enemy target, float range, out float damage)
    {
        // 경계에 닿은 대상은 포함하고 사거리 밖에서는 피해를 계산하지 않는다.
        damage = 0f;
        Vector2 offset = target.transform.position - player.transform.position; // 평면상의 상대 위치
        range = Mathf.Max(0f, range);
        if (offset.sqrMagnitude > range * range)
        {
            return false;
        }

        damage = Data.GetDamage();
        if (damage <= 0f)
        {
            return false;
        }

        return true;
    }

    // player와 적 관리자 enemySpawner로 시전하고 성공한 경우에만 쿨다운을 시작하도록 알린다.
    public abstract bool TryCast(Player player, EnemySpawner enemySpawner);
}