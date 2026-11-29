using TMPro;
using UnityEngine;

public class RunResultPanel : MonoBehaviour
{
    [SerializeField] 
    private TMP_Text _reachedStageText;
    [SerializeField] 
    private TMP_Text _smallSlimeText;
    [SerializeField] 
    private TMP_Text _mediumSlimeText;
    [SerializeField] 
    private TMP_Text _largeSlimeText;
    [SerializeField]
    private TMP_Text _bossText;
    [SerializeField]
    private TMP_Text _clearedStagesText;
    [SerializeField]
    private TMP_Text _totalScoreText;
    [SerializeField] 
    private TMP_Text _earnedPointsText;

    public void Show(
        int reachedStage,
        (int Count, int Score) small,
        (int Count, int Score) medium,
        (int Count, int Score) large,
        (int Count, int Score) boss,
        (int Count, int Score) stages,
        int totalScore,
        int earnedPoints)
    {
        // 정산 값을 채운 뒤 팝업을 표시한다.
        _reachedStageText.text = $"Stage {reachedStage}";
        _smallSlimeText.text = FormatResult(small);
        _mediumSlimeText.text = FormatResult(medium);
        _largeSlimeText.text = FormatResult(large);
        _bossText.text = FormatResult(boss);
        _clearedStagesText.text = FormatResult(stages);
        _totalScoreText.text = $"{totalScore:N0}점";
        _earnedPointsText.text = $"+{earnedPoints:N0} 포인트";

        gameObject.SetActive(true);
    }

    private static string FormatResult((int Count, int Score) result)
    {
        return $"{result.Count:N0} / {result.Score:N0}점";
    }
}