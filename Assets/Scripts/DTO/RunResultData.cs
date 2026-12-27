// 현재 회차가 종료된 시점의 정산 데이터를 보관한다.
public sealed class RunResultData
{
    // 회차 종료 정보
    public int ReachedStage { get; }
    public float SurvivalTime { get; }
    public int ReachedLevel { get; }

    // 몬스터 종류별 처치 수와 획득 점수
    // 명명된 값 튜플
    // C# 7.0 이상에서 지원하는 기능으로, 필드 이름을 지정할 수 있어 가독성이 향상된다.
    public (int Count, int Score) SmallSlime { get; }
    public (int Count, int Score) MediumSlime { get; }
    public (int Count, int Score) LargeSlime { get; }
    public (int Count, int Score) Boss { get; }

    public int ClearedStages { get; } // 완료한 구역 수로 점수에 합산하지 않는다.
    public int BonusScore { get; } // 처치 보너스와 레벨업 카드 점수를 합한 표시값

    // 최종 정산 정보
    public int TotalScore { get; }
    public int EarnedPoints { get; }

    // 보스를 포함한 전체 몬스터 처치 수
    public int TotalKills =>
        SmallSlime.Count +
        MediumSlime.Count +
        LargeSlime.Count +
        Boss.Count;

    // 회차 종료 시 확정된 데이터를 전달받아 정산 정보를 생성한다.
    // reachedStage, survivalTime(초), reachedLevel은 종료 시 도달 구역, 생존 시간, 레벨이다.
    // smallSlime, mediumSlime, largeSlime, boss는 각 종류의 처치 수와 점수다.
    // clearedStages는 완료 구역 수, totalScore와 earnedPoints는 최종 점수와 지급 포인트다.
    // bonusScore는 totalScore에 이미 포함된 추가 점수다.
    public RunResultData(
        int reachedStage,
        float survivalTime,
        int reachedLevel,
        (int Count, int Score) smallSlime,
        (int Count, int Score) mediumSlime,
        (int Count, int Score) largeSlime,
        (int Count, int Score) boss,
        int clearedStages,
        int totalScore,
        int earnedPoints,
        int bonusScore = 0)
    {
        // 회차 종료 시점의 진행 상태를 저장한다.
        ReachedStage = reachedStage;
        SurvivalTime = survivalTime;
        ReachedLevel = reachedLevel;

        // 몬스터 처치와 스테이지 클리어 결과를 저장한다.
        SmallSlime = smallSlime;
        MediumSlime = mediumSlime;
        LargeSlime = largeSlime;
        Boss = boss;
        ClearedStages = clearedStages;

        // 기존 정산 공식으로 확정된 점수와 보상을 저장한다.
        BonusScore = bonusScore;
        TotalScore = totalScore;
        EarnedPoints = earnedPoints;
    }
}

/*

구분	                Tuple	        ValueTuple
자료형	                Class	          Struct
타입	               참조 타입	     값 타입
명명된 요소	            불가능	           가능
요소 수정	            불가능	           가능
독립적인 힙 할당	     발생	      일반적으로 불필요
문법	Tuple         <int, int>	    (int, int)
 
*/
