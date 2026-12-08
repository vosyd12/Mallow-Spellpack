public struct PlayerState
{
    public string Name;
    public int Level;
    public int Exp;
    public int Point;

    public int HP;
    public int MaxHP;
    public float MoveSpeed;

    // 보너스는 0.05f가 +5%다.
    public float SkillDamageBonus;
    public ElementDamageBonuses ElementDamage;

    // 확률 0.06f는 6%, 배율 1.50f는 피해 150%다.
    public float CriticalChance;
    public float CriticalMultiplier;
}

public struct ElementDamageBonuses
{
    public float Fire;
    public float Water;
    public float Earth;
    public float Wind;
    public float Lightning;
    public float Pure;

    // 해당 속성 칸에만 장착 카드의 피해 비율을 더한다.
    public void AddBonus(Element element, float bonus)
    {
        switch (element)
        {
            case Element.Fire: Fire += bonus; break;
            case Element.Water: Water += bonus; break;
            case Element.Earth: Earth += bonus; break;
            case Element.Wind: Wind += bonus; break;
            case Element.Lightning: Lightning += bonus; break;
            case Element.Pure: Pure += bonus; break;
        }
    }

    // 피해 처리 단계에서 타격에 해당하는 속성 보너스를 조회한다.
    public float GetBonus(Element element)
    {
        return element switch
        {
            Element.Fire => Fire,
            Element.Water => Water,
            Element.Earth => Earth,
            Element.Wind => Wind,
            Element.Lightning => Lightning,
            Element.Pure => Pure,
            _ => 0f
        };
    }
}

// 로비에서 직접 강화할 항목을 지정한다.
public enum PlayerStat
{
    MaxHP,
    MoveSpeed,
    SkillDamage,
    CriticalChance,
    CriticalDamage
}

// 현재 Player.Job이 사용하는 직업 타입이다.
public enum EPlayerJob
{
    ESward,
    EArcher,
    EWizard
}