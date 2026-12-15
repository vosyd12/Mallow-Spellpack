using UnityEngine;

// 몬스터 크기와 스테이지 클리어 횟수에 따른 경험치 보상을 계산한다.
public class ExperienceReward : MonoBehaviour
{
    [Header("일반 몬스터 기본 경험치")]
    [SerializeField, Min(0)]
    private int _smallExp = 5;          // 소형 몬스터 기본 경험치

    [SerializeField, Min(0)]
    private int _mediumExp = 7;         // 중형 몬스터 기본 경험치

    [SerializeField, Min(0)]
    private int _largeExp = 10;         // 대형 몬스터 기본 경험치

    [Header("보스 기본 경험치")]
    [SerializeField, Min(0)]
    private int _bossExp = 30;          // 보스 기본 경험치

    [Header("스테이지 클리어 보너스")]
    [SerializeField, Min(0)]
    private int _normalExpBonus = 1;    // 일반 몬스터 클리어당 추가 경험치

    [SerializeField, Min(0)]
    private int _bossExpBonus = 5;      // 보스 클리어당 추가 경험치

    // 기본 경험치와 스테이지 보너스를 합산해 최종 지급량을 반환한다.
    public int Calculate(
        EnemySize size,
        bool isBoss,
        int clearedStages)
    {
        int baseExp = GetBaseExperience(size, isBoss);

        // 기본 경험치가 없는 몬스터는 경험치 구슬을 생성하지 않는다.
        if (baseExp <= 0)
        {
            return 0;
        }

        int clearCount = Mathf.Max(0, clearedStages);

        int bonusPerStage = isBoss
            ? _bossExpBonus
            : _normalExpBonus;

        return baseExp + clearCount * bonusPerStage;
    }

    // 보스 여부와 몬스터 크기에 해당하는 기본 경험치를 반환한다.
    private int GetBaseExperience(
        EnemySize size,
        bool isBoss)
    {
        // 보스는 외형 크기와 관계없이 전용 경험치를 사용한다.
        if (isBoss)
        {
            return _bossExp;
        }

        return size switch
        {
            EnemySize.Small => _smallExp,
            EnemySize.Medium => _mediumExp,
            EnemySize.Large => _largeExp,
            _ => 0
        };
    }
}