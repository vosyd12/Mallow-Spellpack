using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 번호, 보스 게이지, 보스 등장과 남은 시간을 표시한다.
public class StageInfo : MonoBehaviour
{
    private static readonly int StartCountdownHash =
    Animator.StringToHash("StartCountdown");

    [SerializeField]
    private TMP_Text _stageNumberText;
    [SerializeField]
    private Image _bossFill;
    [SerializeField]
    private GameObject _bossHealthRoot;

    [Header("보스 등장 진행도")]
    [SerializeField]
    private GameObject _bossApproachRoot;
    [SerializeField]
    private Graphic _bossApproachCrown;
    [SerializeField]
    private Image[] _bossApproachCells;
    [SerializeField]
    private Color _emptyApproachColor = new(0.18f, 0.15f, 0.24f);
    [SerializeField]
    private Color _filledApproachColor = new(1f, 0.69f, 0.25f);

    private int _shownApproachCount = -1;
    private int _shownApproachFilled = -1;

    [SerializeField]
    private Image _goldImage;

    [SerializeField]
    private TMP_Text _goldText;

    [SerializeField] 
    private GameObject _bossAnnouncementRoot;
    [SerializeField] 
    private Animator _bossTimerAnimator;
    [SerializeField] 
    private TMP_Text _bossTimerText;

    [SerializeField, Header("화면 밖 보스"), Min(1f)]
    private float _bossCrownSize = 80f;     // 왕관 한 변의 UI 크기

    private BossDirectionIndicator _bossDirection;

    [Header("보스 회중시계")]
    [SerializeField]
    private RectTransform _watchHand;

    [SerializeField]
    private Image _watchBody;

    [SerializeField]
    private Image _watchGlow;

    [SerializeField]
    private RectTransform _watchRoot;

    [Header("보스 타이머 연출")]
    [SerializeField]
    private Color _normalColor = Color.white;

    [SerializeField]
    private Color _warningColor = new Color(1f, 0.65f, 0.2f);

    [SerializeField]
    private Color _dangerColor = new Color(1f, 0.3f, 0.25f);

    [SerializeField, Min(0f)]
    private float _shakeStrength = 2f;       // 기본 흔들림 범위

    [SerializeField, Min(0f)]
    private float _shakeFrequency = 20f;     // 흔들림 각속도

    [SerializeField, Min(0f)]
    private float _pulseStrength = 0.12f;    // 위험 단계 맥동 크기

    private Vector2 _watchOriginPosition;
    private Vector3 _watchOriginScale;
    private Quaternion _watchHandOriginRotation;

    public event Action<float> BossCountdownUpdated;
    public event Action BossCountdownCancelled;

    [SerializeField]
    private AnimationClip _bossCountdownClip;

    private int _showBossSeconds = -1;

    // 회중시계 애니메이션을 초기화할 기준 위치와 회전값을 저장한다.
    private void Awake()
    {
        // 시계 본체가 연결된 경우에만 초기 위치와 크기를 저장한다.
        if (_watchRoot != null)
        {
            _watchOriginPosition = _watchRoot.anchoredPosition;
            _watchOriginScale = _watchRoot.localScale;
        }

        // 시곗바늘의 원본 방향을 회전 시작점으로 사용한다.
        if (_watchHand != null)
        {
            _watchHandOriginRotation = _watchHand.localRotation;
        }
    }

    public void SetInfo(
        int stageNumber,
        float healthRatio,
        bool showingBossHealth)
    {
        _stageNumberText.text = $"STAGE {stageNumber:00}";
        _bossHealthRoot?.SetActive(showingBossHealth);
        _bossApproachRoot?.SetActive(!showingBossHealth);
        RoundedBarFill.SetAmount(_bossFill, Mathf.Clamp01(healthRatio));
    }

    // 페이지 선택이 끝난 레벨만 칸에 반영하고 새로 찬 칸은 잠깐 밝게 표시한다.
    public void SetBossApproach(int filled, int count)
    {
        if (_bossApproachCells == null || _bossApproachCells.Length == 0)
        {
            return;
        }

        count = Mathf.Clamp(count, 0, _bossApproachCells.Length);
        filled = Mathf.Clamp(filled, 0, count);
        if (_shownApproachCount == count && _shownApproachFilled == filled)
        {
            return;
        }

        bool sameCycle = _shownApproachCount == count && filled > _shownApproachFilled;
        for (int i = 0; i < _bossApproachCells.Length; i++)
        {
            Image cell = _bossApproachCells[i];
            cell.gameObject.SetActive(i < count);
            if (i >= count)
            {
                continue;
            }

            Color target = i < filled ? _filledApproachColor : _emptyApproachColor;
            if (sameCycle && i >= _shownApproachFilled && i < filled)
            {
                cell.CrossFadeColor(Color.white, 0f, true, true);
                cell.CrossFadeColor(target, 0.24f, true, true);
            }
            else
            {
                cell.CrossFadeColor(target, 0f, true, true);
            }
        }

        if (_bossApproachCrown != null)
        {
            _bossApproachCrown.CrossFadeAlpha(filled == count ? 1f : 0.78f, 0.18f, true);
        }

        _shownApproachCount = count;
        _shownApproachFilled = filled;
    }

    // 등장 연출 중에는 기존 보스 안내만 표시한다.
    public void ShowBossIntro()
    {
        _bossAnnouncementRoot.SetActive(true);
        ResetWatchVisual();
    }

    // 첫 보스전에서 왕관을 만들고 이후 스테이지에서도 재사용한다.
    public void TrackBoss(Transform target, Camera worldCamera)
    {
        if (_bossDirection == null)
        {
            SafeAreaLayout area = GetComponentInParent<SafeAreaLayout>();
            // HUD 참조가 누락된 경우에도 전투와 타이머는 계속 진행한다.
            if (area == null)
            {
                Debug.LogWarning("보스 왕관에 사용할 SafeArea가 없습니다.", this);
                return;
            }

            _bossDirection = BossDirectionIndicator.Create(area);
        }

        _bossDirection.Track(target, worldCamera, _bossCrownSize);
    }

    // 보스전 시작 시 타이머와 시각 효과를 초기 상태로 설정한다.
    public void StartBossTimer(float fightDuration)
    {
        BossCountdownCancelled?.Invoke();

        ResetWatchVisual();

        if (_bossTimerAnimator != null)
        {
            _bossTimerAnimator.gameObject.SetActive(true);
            _bossTimerAnimator.enabled = _watchHand == null;
        }

        if (_watchRoot != null)
        {
            _watchRoot.gameObject.SetActive(true);
        }

        SetBossTimerSeconds(Mathf.CeilToInt(fightDuration));

        // 회중시계가 연결되지 않았다면 기존 모래시계 애니메이션을 사용한다.
        if (_watchHand == null &&
            _bossTimerAnimator != null)
        {
            StartBossTimerAnimation(fightDuration);
        }
    }

    // 실제 보스 전투 제한 시간에 맞춰 모래시계 재생 속도를 조절한다.
    public void StartBossTimerAnimation(float fightDuration)
    {
        // 제한 시간이 유효하지 않으면 애니메이션을 시작하지 않는다.
        if (fightDuration <= 0f)
        {
            Debug.LogError("보스 전투 제한 시간을 확인하세요.", this);
            return;
        }

        // 재생 시간을 계산할 애니메이션 클립이 연결됐는지 확인한다.
        if (_bossCountdownClip == null || 
            _bossCountdownClip.length <= 0f)
        {
            Debug.LogError("보스 카운트다운 애니메이션을 확인하세요.", this);
            return;
        }

        // 애니메이션이 실제 제한 시간 동안 재생되도록 속도를 계산한다.
        float animationSpeed = _bossCountdownClip.length / fightDuration;

        _bossTimerAnimator.updateMode = AnimatorUpdateMode.Normal;
        _bossTimerAnimator.speed = animationSpeed;

        // 전투 시작 시점의 숫자와 모래시계 애니메이션을 함께 갱신한다.
        SetBossTimerSeconds(Mathf.CeilToInt(fightDuration));
        _bossTimerAnimator.SetTrigger(StartCountdownHash);
    }

    // 남은 시간을 00:30 형식으로 표시하고 중복 갱신을 방지한다.
    public void SetBossTimerSeconds(int seconds)
    {
        seconds = Mathf.Max(0, seconds);

        // 이미 같은 시간이 표시되고 있다면 텍스트를 다시 생성하지 않는다.
        if (_showBossSeconds == seconds)
        {
            return;
        }

        _showBossSeconds = seconds;

        _bossTimerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }

    // 보스전 종료 시 진행 중인 타이머와 중앙 카운트다운을 정리한다.
    public void HideBossPresentation()
    {
        // 아직 보스전을 시작하지 않은 경우에는 왕관이 없다.
        if (_bossDirection != null)
        {
            _bossDirection.Hide();
        }

        BossCountdownCancelled?.Invoke();

        ResetWatchVisual();

        // 기존 모래시계의 재생 상태를 다음 보스전에 맞춰 초기화한다.
        if (_bossTimerAnimator != null)
        {
            if (_bossTimerAnimator.isActiveAndEnabled)
            {
                _bossTimerAnimator.ResetTrigger(StartCountdownHash);
            }

            _bossTimerAnimator.speed = 1f;
            _bossTimerAnimator.gameObject.SetActive(false);
        }

        if (_watchRoot != null)
        {
            _watchRoot.gameObject.SetActive(false);
        }

        _bossAnnouncementRoot.SetActive(false);

        _showBossSeconds = -1;
    }

    // 실제 제한 시간에 맞춰 숫자, 시곗바늘과 중앙 카운트다운을 갱신한다.
    public void UpdateBossTimer(float remaining, float duration)
    {
        // 유효하지 않은 제한 시간에서는 비율 계산을 중단한다.
        if (duration <= 0f)
        {
            return;
        }

        remaining = Mathf.Clamp(remaining, 0f, duration);

        int seconds = Mathf.CeilToInt(remaining);
        float progress = 1f - remaining / duration;

        SetBossTimerSeconds(seconds);

        // 현재 전투의 진행 비율만큼 시곗바늘을 시계 방향으로 회전한다.
        if (_watchHand != null)
        {
            _watchHand.localRotation =
                _watchHandOriginRotation *
                Quaternion.Euler(0f, 0f, -360f * progress);
        }

        UpdateWatchVisual(remaining, duration);

        // 마지막 5초의 실제 남은 시간을 중앙 카운트다운에 전달한다.
        if (remaining <= 5f)
        {
            BossCountdownUpdated?.Invoke(remaining);
        }
    }

    // 보스전의 남은 시간에 따라 시계 색상과 발광, 흔들림을 변경한다.
    private void UpdateWatchVisual(float remaining, float duration)
    {
        float elapsed = duration - remaining;

        Color bodyColor = _normalColor;
        float glowAlpha = 0f;
        float shake = 0f;
        float scale = 1f;

        // 마지막 2초에는 가장 강한 경고 효과를 적용한다.
        if (remaining <= 2f)
        {
            bodyColor = _dangerColor;
            glowAlpha = 1f;
            shake = _shakeStrength * 2.5f;

            scale += Mathf.Abs(Mathf.Sin(elapsed * 14f))
                * _pulseStrength * 1.5f;
        }
        // 마지막 5초에는 붉은색 맥동과 흔들림을 적용한다.
        else if (remaining <= 5f)
        {
            bodyColor = _dangerColor;
            glowAlpha = 0.8f;
            shake = _shakeStrength * 1.5f;

            scale += Mathf.Abs(Mathf.Sin(elapsed * 10f))
                * _pulseStrength;
        }
        // 마지막 10초에는 주황색 경고와 약한 흔들림을 적용한다.
        else if (remaining <= 10f)
        {
            bodyColor = _warningColor;
            glowAlpha = 0.6f;
            shake = _shakeStrength;
        }
        // 마지막 15초에는 시계 테두리의 발광을 시작한다.
        else if (remaining <= 15f)
        {
            glowAlpha = 0.4f;
        }

        // 시계 본체와 발광 이미지에 현재 경고 단계의 값을 반영한다.
        if (_watchBody != null)
        {
            _watchBody.color = bodyColor;
        }

        if (_watchGlow != null)
        {
            Color glowColor = bodyColor;

            glowColor.a = glowAlpha;
            _watchGlow.color = glowColor;
        }

        // 기존 레이아웃을 기준으로 시계 본체에만 흔들림과 맥동을 적용한다.
        if (_watchRoot != null)
        {
            float offset = Mathf.Sin(elapsed * _shakeFrequency) * shake;

            _watchRoot.anchoredPosition =
                _watchOriginPosition + Vector2.right * offset;

            _watchRoot.localScale = _watchOriginScale * scale;
        }
    }

    // 시간 초과 시 시곗바늘을 정지하고 마지막 숫자 0을 표시한다.
    public void ShowBossTimeOut()
    {
        // 아직 보스전을 시작하지 않은 경우에는 왕관이 없다.
        if (_bossDirection != null)
        {
            _bossDirection.Hide();
        }

        SetBossTimerSeconds(0);

        ResetWatchVisual();

        // 모래시계 호환 모드에서도 추가 재생을 정지한다.
        if (_bossTimerAnimator != null &&
            _bossTimerAnimator.isActiveAndEnabled)
        {
            _bossTimerAnimator.speed = 0f;
        }

        BossCountdownUpdated?.Invoke(0f);
    }

    // 이전 보스전의 흔들림, 회전, 발광과 색상 변화를 초기화한다.
    private void ResetWatchVisual()
    {
        // 시계 본체를 원래 위치와 크기로 복원한다.
        if (_watchRoot != null)
        {
            _watchRoot.anchoredPosition = _watchOriginPosition;
            _watchRoot.localScale = _watchOriginScale;
        }

        // 시곗바늘과 본체 색상을 초기 상태로 복원한다.
        if (_watchHand != null)
        {
            _watchHand.localRotation = _watchHandOriginRotation;
        }

        if (_watchBody != null)
        {
            _watchBody.color = _normalColor;
        }

        // 발광 이미지는 원래 색상을 유지한 채 투명하게 만든다.
        if (_watchGlow != null)
        {
            Color color = _watchGlow.color;

            color.a = 0f;
            _watchGlow.color = color;
        }
    }
}
