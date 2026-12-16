using TMPro;
using UnityEngine;

// 실제 보스전 제한 시간에 맞춰 중앙 카운트다운 연출을 제어한다.
[RequireComponent(typeof(CountdownParticleEffect))]
public class BossCountdownView : MonoBehaviour
{
    [Header("보스 카운트다운 참조")]
    [SerializeField]
    private StageInfo _stageInfo;

    [SerializeField]
    private GameObject _countdownRoot;

    [SerializeField]
    private TMP_Text _countdownText;

    [SerializeField]
    private Animator _countdownAnimator;

    private CountdownParticleEffect _particleEffect;

    private const int CountdownStartSeconds = 5;

    private static readonly int[] CountdownStateHashes =
    {
        Animator.StringToHash("Base Layer.Countdown0"),
        Animator.StringToHash("Base Layer.Countdown1"),
        Animator.StringToHash("Base Layer.Countdown2"),
        Animator.StringToHash("Base Layer.Countdown3"),
        Animator.StringToHash("Base Layer.Countdown4"),
        Animator.StringToHash("Base Layer.Countdown5")
    };

    private static readonly string[] CountdownNumbers =
    {
        "0", "1", "2", "3", "4", "5"
    };

    private int _currentNumber = -1;

    private bool _isReady;

    // 카운트다운에 필요한 참조를 확인하고 초기 상태를 설정한다.
    private void Awake()
    {
        // 필수 참조가 누락됐다면 이벤트 구독과 연출 재생을 중단한다.
        if (_stageInfo == null ||
            _countdownRoot == null ||
            _countdownText == null ||
            _countdownAnimator == null ||
            _countdownAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "보스 카운트다운의 Inspector 참조를 확인하세요.",
                this);

            enabled = false;
            return;
        }

        // 표시 영역을 숨겨도 이벤트 수신 컴포넌트는 활성 상태를 유지한다.
        if (_countdownRoot == gameObject)
        {
            Debug.LogError(
                "카운트다운 표시 영역은 별도의 자식 오브젝트로 연결하세요.",
                this);

            enabled = false;
            return;
        }

        _isReady = true;

        _particleEffect = GetComponent<CountdownParticleEffect>();
        _countdownAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;

        ResetCountdown();
    }

    // 카운트다운 UI가 활성화되면 보스전 시간 변경과 취소 이벤트를 구독한다.
    private void OnEnable()
    {
        if (!_isReady)
        {
            return;
        }

        _stageInfo.BossCountdownUpdated += UpdateCountdown;
        _stageInfo.BossCountdownCancelled += ResetCountdown;
    }

    // 카운트다운 UI가 비활성화되면 이벤트 구독과 진행 중인 연출을 정리한다.
    private void OnDisable()
    {
        if (!_isReady)
        {
            return;
        }

        // StageInfo가 먼저 제거된 경우에는 구독 해제를 생략한다.
        if (_stageInfo != null)
        {
            _stageInfo.BossCountdownUpdated -= UpdateCountdown;
            _stageInfo.BossCountdownCancelled -= ResetCountdown;
        }

        ResetCountdown();
    }

    // 실제 보스전의 남은 시간을 기준으로 표시할 숫자와 애니메이션 위치를 결정한다.
    private void UpdateCountdown(float remaining)
    {
        // 마지막 5초 이전에는 중앙 카운트다운을 표시하지 않는다.
        if (remaining > CountdownStartSeconds)
        {
            ResetCountdown();
            return;
        }

        int number = Mathf.Clamp(
            Mathf.CeilToInt(remaining),
            0,
            CountdownStartSeconds);

        // 제한 시간이 만료되면 마지막 숫자 0을 한 번만 재생한다.
        if (number == 0)
        {
            ShowFinalCountdown();
            return;
        }

        // 표시할 숫자가 변경되는 순간에만 텍스트를 교체한다.
        if (_currentNumber != number)
        {
            ShowNumber(number);
        }

        // 현재 숫자가 시작된 이후의 실제 경과 비율을 계산한다.
        float normalizedTime = Mathf.Clamp01(number - remaining);

        ApplyAnimationTime(number, normalizedTime);
    }

    // 현재 숫자와 해당 단계에 사용할 파티클을 표시한다.
    private void ShowNumber(int number)
    {
        // 카운트다운 표시 영역이 숨겨져 있으면 먼저 활성화한다.
        if (!_countdownRoot.activeSelf)
        {
            _countdownRoot.SetActive(true);
        }

        _currentNumber = number;

        _countdownText.text = CountdownNumbers[number];

        // 현재 숫자에 맞춰 미리 배치된 파티클의 표시 수량을 결정한다.
        _particleEffect?.ShowParticles(number);
    }

    // 실제 전투 시간에 해당하는 Animation Clip의 위치를 적용한다.
    private void ApplyAnimationTime(
        int number,
        float normalizedTime)
    {
        // 전투 타이머가 애니메이션 진행 위치를 직접 결정한다.
        _countdownAnimator.speed = 0f;

        _countdownAnimator.Play(
            CountdownStateHashes[number],
            0,
            normalizedTime);

        _countdownAnimator.Update(0f);
    }

    // 시간 초과 시 숫자 0의 마지막 연출을 독립적으로 재생한다.
    private void ShowFinalCountdown()
    {
        // 동일한 시간 초과 이벤트가 반복되어도 연출을 다시 시작하지 않는다.
        if (_currentNumber == 0)
        {
            return;
        }

        ShowNumber(0);

        // 전투가 종료된 이후에도 마지막 연출이 진행되도록 한다.
        _countdownAnimator.speed = 1f;

        _countdownAnimator.Play(
            CountdownStateHashes[0],
            0,
            0f);

        _countdownAnimator.Update(0f);
    }

    // 보스 처치, 플레이어 사망 또는 다음 전투 진입 시 연출을 정리한다.
    private void ResetCountdown()
    {
        _currentNumber = -1;

        // 이전 카운트다운의 파티클 표시 상태를 초기화한다.
        _particleEffect?.ResetParticles();

        if (_countdownAnimator != null)
        {
            _countdownAnimator.speed = 0f;
        }

        if (_countdownText != null)
        {
            _countdownText.text = string.Empty;
        }

        if (_countdownRoot != null &&
            _countdownRoot.activeSelf)
        {
            _countdownRoot.SetActive(false);
        }
    }
}