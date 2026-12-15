// 공격 속성과 피격 대상의 속성을 비교하여 상성과 피해 배율을 반환한다.
public static class ElementAffinity
{
    private const float NormalMultiplier = 1f;      // 일반 피해 배율
    private const float WeakMultiplier = 1.1f;      // 약점 피해 배율
    private const float ResistMultiplier = 0.9f;    // 저항 피해 배율

    // 공격 속성과 피격 대상의 속성을 비교하여 상성을 판정한다.
    public static AffinityType Resolve(
        Element attackElement,
        Element targetElement)
    {
        // 무속성이나 유효하지 않은 속성은 상성 판정에서 제외한다.
        if (!IsValidElement(attackElement) ||
            !IsValidElement(targetElement))
        {
            return AffinityType.Normal;
        }

        // 동일한 속성 사이에는 피해 보정을 적용하지 않는다.
        if (attackElement == targetElement)
        {
            return AffinityType.Normal;
        }

        // 공격 속성이 대상의 약점을 찌르면 약점 피해를 적용한다.
        if (IsWeakAgainst(attackElement, targetElement))
        {
            return AffinityType.Weak;
        }

        // 반대 방향의 상성이 성립하면 저항 피해를 적용한다.
        if (IsWeakAgainst(targetElement, attackElement))
        {
            return AffinityType.Resist;
        }

        return AffinityType.Normal;
    }

    // 상성 판정 결과에 해당하는 피해 배율을 반환한다.
    public static float GetMultiplier(AffinityType affinity)
    {
        return affinity switch
        {
            AffinityType.Weak => WeakMultiplier,
            AffinityType.Resist => ResistMultiplier,
            _ => NormalMultiplier
        };
    }

    // 상성 판정에 참여할 수 있는 공격 속성인지 확인한다.
    private static bool IsValidElement(Element element)
    {
        return element is
            Element.Fire or
            Element.Wind or
            Element.Water or
            Element.Earth or
            Element.Lightning;
    }

    // 공격 속성이 피격 대상의 약점을 찌르는 조합인지 확인한다.
    private static bool IsWeakAgainst(
        Element attackElement,
        Element targetElement)
    {
        return attackElement switch
        {
            Element.Fire => 
                targetElement == Element.Wind,

            Element.Wind => 
                targetElement == Element.Water,

            Element.Water => 
                targetElement == Element.Earth,

            Element.Earth => 
                targetElement == Element.Lightning,

            Element.Lightning => 
                targetElement == Element.Fire,

            _ => false
        };
    }
}

/*
 
| 공격 ＼ 대상 | 불 | 바람 | 물 | 땅 | 번개 | 무속성 |
|---|---:|---:|---:|---:|---:|---:|
| 불 | 100% | 🔴 110% | 100% | 100% | 🔵 90% | 100% |
| 바람 | 🔵 90% | 100% | 🔴 110% | 100% | 100% | 100% |
| 물 | 100% | 🔵 90% | 100% | 🔴 110% | 100% | 100% |
| 땅 | 100% | 100% | 🔵 90% | 100% | 🔴 110% | 100% |
| 번개 | 🔴 110% | 100% | 100% | 🔵 90% | 100% | 100% |
| 무속성 | 100% | 100% | 100% | 100% | 100% | 100% |

*/