using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI 표시용 PlayerInfo
// 플레이어 레벨과 다음 레벨까지의 경험치를 HUD에 표시한다.
public class PlayerInfo : MonoBehaviour
{
    [SerializeField]
    private TMP_Text _nameText;

    [SerializeField]
    private TMP_Text _levelText;

    [SerializeField]
    private Image _expFill;

    [SerializeField]
    private TMP_Text _expText;

    [SerializeField]
    private Button _levelUpButton;

    [Header("경험치 획득 연출")]
    [SerializeField]
    private Image _expHighlight;

    [SerializeField, Min(0.01f)]
    private float _expFillDuration = 0.2f; // 경험치 바 증가 시간(초)

    private float _displayedExpRatio;       // 현재 화면에 표시 중인 경험치 비율
    private float _startExpRatio;           // 애니메이션 시작 비율
    private float _targetExpRatio;          // 실제 도달해야 하는 경험치 비율
    private float _expAnimationTime;        // 애니메이션 경과 시간

    private int _displayedLevel;            // 이전 레벨과 현재 레벨 비교

    private bool _isInitialized;            // 최초 UI 표시 여부
    private bool _isExpAnimating;           // 경험치 증가 연출 진행 여부

    // 경험치 증가 연출이 진행 중일 때만 채움량을 갱신한다.
    private void Update()
    {
        // 진행 중인 연출이 없으면 UI 상태를 유지한다.
        if (!_isExpAnimating)
        {
            return;
        }

        UpdateExpAnimation();
    }

    // 실제 플레이어 데이터를 표시하고 경험치 변화에 맞춰 연출을 갱신한다.
    public void SetInfo(
        int level,
        int exp,
        int levelExp)
    {
        _levelText.text = $"Lv. {level}";
        _expText.text = $"{exp} / {levelExp}";

        float ratio = levelExp > 0
            ? Mathf.Clamp01((float)exp / levelExp)
            : 0f;

        // 최초 표시와 레벨 변경 시 이전 레벨의 채움량을 이어받지 않는다.
        if (!_isInitialized || _displayedLevel != level)
        {
            _displayedLevel = level;
            _isInitialized = true;

            SetExpImmediately(ratio);
        }
        // 경험치가 감소하거나 초기화된 경우 실제 수치를 즉시 반영한다.
        else if (ratio < _targetExpRatio)
        {
            SetExpImmediately(ratio);
        }
        // 새로운 경험치를 획득했을 때만 증가 연출을 시작한다.
        else if (ratio > _targetExpRatio)
        {
            StartExpAnimation(ratio);
        }

        // 레벨업 버튼이 있는 씬에서만 클릭 가능 상태를 갱신한다.
        if (_levelUpButton != null)
        {
            _levelUpButton.interactable =
                levelExp > 0 && exp >= levelExp;
        }
    }

    // 초기 표시와 레벨 변경 시 경험치 바를 실제 비율로 맞춘다.
    private void SetExpImmediately(float ratio)
    {
        _isExpAnimating = false;

        _displayedExpRatio = ratio;
        _startExpRatio = ratio;
        _targetExpRatio = ratio;
        _expAnimationTime = 0f;

        RoundedBarFill.SetAmount(_expFill, ratio);

        SetHighlight(ratio);
    }

    // 현재 표시 위치에서 새 목표 경험치까지 증가 연출을 시작한다.
    private void StartExpAnimation(float targetRatio)
    {
        _startExpRatio = _displayedExpRatio;
        _targetExpRatio = targetRatio;
        _expAnimationTime = 0f;
        _isExpAnimating = true;

        // 실제 획득한 구간을 먼저 밝게 표시한다.
        SetHighlight(_targetExpRatio);
    }

    // 시간이 지날수록 목표 비율에 부드럽게 도달하도록 채움량을 계산한다.
    private void UpdateExpAnimation()
    {
        _expAnimationTime += Time.deltaTime;

        float progress = Mathf.Clamp01(
            _expAnimationTime / Mathf.Max(0.01f, _expFillDuration));

        float easedProgress =
            1f - (1f - progress) * (1f - progress);

        _displayedExpRatio = Mathf.Lerp(
            _startExpRatio,
            _targetExpRatio,
            easedProgress);

        RoundedBarFill.SetAmount(
            _expFill,
            _displayedExpRatio);

        // 목표 경험치에 도달하면 추가 갱신을 종료한다.
        if (progress >= 1f)
        {
            _isExpAnimating = false;
        }
    }

    // 증가 구간 표시용 이미지가 연결된 경우에만 채움량을 갱신한다.
    private void SetHighlight(float ratio)
    {
        // 강조 이미지가 없어도 기본 경험치 바는 정상적으로 동작한다.
        if (_expHighlight == null)
        {
            return;
        }

        RoundedBarFill.SetAmount(_expHighlight, ratio);
    }
}
