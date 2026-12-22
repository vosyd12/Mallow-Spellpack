using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 회차 종료 결과와 점수 증가 연출을 표시한다.
public class RunResultPanel : MonoBehaviour
{
    [Header("기존 정산 정보")]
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
    private TMP_Text _totalScoreText;
    [SerializeField]
    private TMP_Text _earnedPointsText;

    [Header("추가 정산 정보")]
    [SerializeField]
    private TMP_Text _resultTitleText;
    [SerializeField]
    private TMP_Text _survivalTimeText;
    [SerializeField]
    private TMP_Text _totalKillsText;
    [SerializeField]
    private TMP_Text _reachedLevelText;
    [SerializeField]
    private TMP_Text _bossHealthText;

    [Header("결과창 연출")]
    [SerializeField]
    private RectTransform _window;
    [SerializeField]
    private CanvasGroup[] _resultRows;
    [SerializeField]
    private CanvasGroup _buttonGroup;
    [SerializeField]
    private Button _confirmButton;

    [SerializeField, Min(0.01f)]
    private float _slideDuration = 0.25f;      // 결과창 이동 시간

    [SerializeField, Min(0f)]
    private float _slideDistance = 100f;       // 결과창 시작 위치 차이

    [SerializeField, Min(0f)]
    private float _rowInterval = 0.08f;        // 항목별 등장 간격

    [SerializeField, Min(0.01f)]
    private float _rowFadeDuration = 0.15f;    // 항목별 페이드 시간

    [SerializeField, Min(0.01f)]
    private float _countDuration = 0.6f;       // 점수 증가 시간

    [SerializeField, Min(0.01f)]
    private float _punchDuration = 0.2f;       // 최종 점수 반동 시간

    [SerializeField, Min(0f)]
    private float _punchStrength = 0.15f;      // 최종 점수 확대 비율

    [SerializeField, Min(0.01f)]
    private float _buttonFadeDuration = 0.2f;  // 버튼 등장 시간

    [SerializeField]
    private AnimationCurve _slideCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private Vector2 _windowOriginPosition;
    private Vector3 _scoreOriginScale;

    private bool _isShowing;

    // 결과창 이동과 점수 반동에 사용할 기준값을 저장한다.
    private void Awake()
    {
        if (_window != null)
        {
            _windowOriginPosition = _window.anchoredPosition;
        }

        _scoreOriginScale = _totalScoreText.rectTransform.localScale;
    }

    // 회차 종료 데이터를 표시하고 결과창 애니메이션을 시작한다.
    public void Show(
        RunEndReason reason,
        int reachedStage,
        float survivalTime,
        int reachedLevel,
        float? bossHealthRatio,
        (int Count, int Score) small,
        (int Count, int Score) medium,
        (int Count, int Score) large,
        (int Count, int Score) boss,
        int bonusScore,
        int totalScore,
        int earnedPoints)
    {
        // 정산창이 이미 표시 중이면 중복 재생을 방지한다.
        if (_isShowing)
        {
            return;
        }

        gameObject.SetActive(true);
        _isShowing = true;

        PreparePresentation();

        // 기존 정산 항목과 배점 정보를 유지한다.
        _reachedStageText.text = $"Stage {reachedStage}";
        _smallSlimeText.text = FormatResult(small);
        _mediumSlimeText.text = FormatResult(medium);
        _largeSlimeText.text = FormatResult(large);
        _bossText.text = FormatResult(boss);

        // 종료 원인과 추가 정산 정보를 연결된 항목에 표시한다.
        if (_resultTitleText != null)
        {
            _resultTitleText.text =
                reason == RunEndReason.BossTimeOut
                    ? "TIME UP"
                    : "GAME OVER";
        }

        if (_survivalTimeText != null)
        {
            int seconds = Mathf.FloorToInt(survivalTime);

            _survivalTimeText.text =
                $"{seconds / 60:00}:{seconds % 60:00}";
        }

        if (_totalKillsText != null)
        {
            int totalKills = small.Count
                + medium.Count
                + large.Count
                + boss.Count;

            _totalKillsText.text = $"{totalKills:N0}";
        }

        if (_reachedLevelText != null)
        {
            _reachedLevelText.text = $"Lv. {reachedLevel}";
        }

        if (_bossHealthText != null)
        {
            _bossHealthText.text = bossHealthRatio.HasValue
                ? $"{bossHealthRatio.Value * 100f:0.#}%"
                : "-";
        }

        StartCoroutine(PlayResultRoutine(totalScore, earnedPoints, bonusScore));
    }

    // 결과창과 버튼을 애니메이션 시작 전 상태로 초기화한다.
    private void PreparePresentation()
    {
        _totalScoreText.text = "0점";
        _earnedPointsText.text = "+0 포인트";

        _totalScoreText.rectTransform.localScale = _scoreOriginScale;

        // 결과창을 최종 위치보다 아래쪽에 배치한다.
        if (_window != null)
        {
            _window.anchoredPosition =
                _windowOriginPosition + Vector2.down * _slideDistance;
        }

        // 각 정산 항목은 등장 순서가 될 때까지 숨긴다.
        if (_resultRows != null)
        {
            foreach (CanvasGroup row in _resultRows)
            {
                if (row != null)
                {
                    row.alpha = 0f;
                }
            }
        }

        // 결과 표시가 끝나기 전까지 확인 버튼 입력을 차단한다.
        if (_buttonGroup != null)
        {
            _buttonGroup.alpha = 0f;
            _buttonGroup.interactable = false;
            _buttonGroup.blocksRaycasts = false;
        }

        if (_confirmButton != null)
        {
            _confirmButton.interactable = false;
        }
    }

    // 결과창 이동, 정산 항목과 버튼 등장을 순서대로 재생한다.
    private IEnumerator PlayResultRoutine(
        int totalScore,
        int earnedPoints,
        int bonusScore)
    {
        yield return SlideInRoutine();

        yield return ShowRowsAndCountRoutine(
            totalScore,
            earnedPoints, bonusScore);

        yield return PunchScoreRoutine();

        yield return ShowButtonRoutine();
    }

    // 결과창을 아래에서 최종 위치까지 이동한다.
    private IEnumerator SlideInRoutine()
    {
        // 이동할 창이 없으면 다음 정산 연출을 진행한다.
        if (_window == null)
        {
            yield break;
        }

        Vector2 startPosition = _window.anchoredPosition;

        float elapsed = 0f;

        while (elapsed < _slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / _slideDuration);

            float weight = _slideCurve.Evaluate(progress);

            _window.anchoredPosition = Vector2.LerpUnclamped(
                startPosition,
                _windowOriginPosition,
                weight);

            yield return null;
        }

        _window.anchoredPosition = _windowOriginPosition;
    }

    // 정산 항목을 순차 표시하면서 점수와 획득 포인트를 증가시킨다.
    private IEnumerator ShowRowsAndCountRoutine(
        int totalScore,
        int earnedPoints,
        int bonusScore)
    {
        int rowCount = _resultRows?.Length ?? 0;

        float rowDuration = rowCount > 0
            ? (rowCount - 1) * _rowInterval + _rowFadeDuration
            : 0f;

        float duration = Mathf.Max(rowDuration, _countDuration);

        float elapsed = 0f;

        int previousScore = -1;
        int previousPoints = -1;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            // 각 항목의 등장 간격에 맞춰 투명도를 변경한다.
            for (int i = 0; i < rowCount; i++)
            {
                CanvasGroup row = _resultRows[i];

                if (row == null)
                {
                    continue;
                }

                float rowElapsed = elapsed - i * _rowInterval;

                row.alpha = Mathf.Clamp01(
                    rowElapsed / _rowFadeDuration);
            }

            float progress = Mathf.Clamp01(
                elapsed / _countDuration);

            float weight = Mathf.SmoothStep(
                0f,
                1f,
                progress);

            int score = Mathf.RoundToInt(totalScore * weight);
            int points = Mathf.RoundToInt(earnedPoints * weight);

            // 표시되는 값이 달라질 때만 텍스트를 갱신한다.
            if (previousScore != score)
            {
                previousScore = score;
                _totalScoreText.text = $"{score:N0}점";
            }

            if (previousPoints != points)
            {
                previousPoints = points;
                _earnedPointsText.text = $"+{points:N0} 포인트";
            }

            yield return null;
        }

        // 부동소수점 오차와 관계없이 최종 정산값을 표시한다.
        _totalScoreText.text = $"{totalScore:N0}점";
        if (bonusScore > 0)
        {
            _totalScoreText.text += $"\n<size=55%>+{bonusScore:N0}\uC810</size>";
        }
        _earnedPointsText.text = $"+{earnedPoints:N0} 포인트";
    }

    // 최종 점수에 도달하면 점수 텍스트를 확대했다가 복구한다.
    private IEnumerator PunchScoreRoutine()
    {
        RectTransform target = _totalScoreText.rectTransform;

        float elapsed = 0f;

        while (elapsed < _punchDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / _punchDuration);

            float scale = 1f
                + Mathf.Sin(progress * Mathf.PI) * _punchStrength;

            target.localScale = _scoreOriginScale * scale;

            yield return null;
        }

        target.localScale = _scoreOriginScale;
    }

    // 정산 애니메이션 종료 후 확인 버튼을 표시하고 입력을 허용한다.
    private IEnumerator ShowButtonRoutine()
    {
        // 버튼 그룹이 연결된 경우 페이드 인을 적용한다.
        if (_buttonGroup != null)
        {
            float elapsed = 0f;

            while (elapsed < _buttonFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                _buttonGroup.alpha = Mathf.Clamp01(
                    elapsed / _buttonFadeDuration);

                yield return null;
            }

            _buttonGroup.alpha = 1f;
            _buttonGroup.interactable = true;
            _buttonGroup.blocksRaycasts = true;
        }

        if (_confirmButton != null)
        {
            _confirmButton.interactable = true;
        }
    }

    // 결과창이 닫히면 진행 중인 연출과 중복 호출 방지 상태를 초기화한다.
    private void OnDisable()
    {
        StopAllCoroutines();

        _isShowing = false;
    }

    // 처치 수와 해당 항목의 점수를 기존 정산 형식으로 변환한다.
    private static string FormatResult((int Count, int Score) result)
    {
        return $"{result.Count:N0} / {result.Score:N0}점";
    }
}