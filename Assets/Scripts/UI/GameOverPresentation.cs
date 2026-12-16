using System.Collections;
using TMPro;
using UnityEngine;

// 회차 종료 원인에 맞는 연출을 재생하고 결과창 표시 시점을 전달한다.
public class GameOverPresentation : MonoBehaviour
{
    [Header("게임 종료 연출 참조")]
    [SerializeField]
    private GameObject _presentationRoot;

    [SerializeField]
    private Animator _animator;

    [SerializeField]
    private TMP_Text _titleText;

    [Header("게임 종료 문구")]
    [SerializeField]
    private string _gameOverTitle = "GAME OVER";

    [SerializeField]
    private string _timeUpTitle = "TIME UP";

    [Header("연출 예외 처리")]
    [SerializeField, Min(1f)]
    private float _maxWaitDuration = 5f;    // 연출 완료 신호 최대 대기 시간

    private static readonly int GameOverStateHash =
        Animator.StringToHash("Base Layer.GameOver");

    private bool _isPlaying;
    private bool _isResultReady;
    private bool _isReady;

    public bool IsPlaying => _isPlaying;

    // 게임 종료 연출에 필요한 참조와 Animator 상태를 초기화한다.
    private void Awake()
    {
        // 필수 참조가 누락되면 종료 연출을 사용할 수 없도록 처리한다.
        if (_presentationRoot == null ||
            _animator == null ||
            _titleText == null ||
            _animator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "게임 종료 연출의 Inspector 참조를 확인하세요.",
                this);

            enabled = false;
            return;
        }

        // 표시 영역을 숨겨도 연출 제어 오브젝트는 활성 상태를 유지한다.
        if (_presentationRoot == gameObject)
        {
            Debug.LogError(
                "게임 종료 표시 영역은 별도의 자식 오브젝트로 연결하세요.",
                this);

            enabled = false;
            return;
        }

        // 전투 시간이 정지되어도 종료 연출은 계속 진행한다.
        _animator.updateMode = AnimatorUpdateMode.UnscaledTime;

        _isReady = true;

        ResetPresentation();
    }

    // 종료 원인에 맞는 연출을 재생하고 결과창 표시 신호를 기다린다.
    public IEnumerator Play(RunEndReason reason)
    {
        // 초기화되지 않았거나 이미 연출 중이면 중복 재생하지 않는다.
        if (!_isReady || _isPlaying)
        {
            yield break;
        }

        _isPlaying = true;
        _isResultReady = false;

        _presentationRoot.SetActive(true);

        // 종료 원인에 따라 표시할 문구를 결정한다.
        _titleText.text = GetTitle(reason);

        // Animator에 필요한 상태가 없으면 정산 처리가 멈추지 않도록 종료한다.
        if (!_animator.isActiveAndEnabled ||
            !_animator.HasState(0, GameOverStateHash))
        {
            Debug.LogError(
                "GameOver Animator 상태를 확인하세요.",
                this);

            ResetPresentation();
            yield break;
        }

        // 이전 재생 위치와 관계없이 종료 연출을 처음부터 시작한다.
        _animator.speed = 1f;
        _animator.Play(GameOverStateHash, 0, 0f);
        _animator.Update(0f);

        float elapsed = 0f;

        // Animation Event가 결과창 표시 시점을 알릴 때까지 기다린다.
        while (!_isResultReady && _isPlaying)
        {
            elapsed += Time.unscaledDeltaTime;

            // 이벤트 누락으로 정산 화면이 영구적으로 대기하는 상황을 방지한다.
            if (elapsed >= _maxWaitDuration)
            {
                Debug.LogWarning(
                    "게임 종료 연출 완료 신호가 없어 결과창으로 진행합니다.",
                    this);

                break;
            }

            yield return null;
        }

        _isPlaying = false;
    }

    // 회차 종료 원인에 대응하는 제목을 반환한다.
    private string GetTitle(RunEndReason reason)
    {
        return reason switch
        {
            RunEndReason.PlayerDeath => _gameOverTitle,
            RunEndReason.BossTimeOut => _timeUpTitle,
            _ => _gameOverTitle
        };
    }

    // Animation Event에서 결과창을 표시할 시점에 호출한다.
    public void NotifyResultReady()
    {
        // 종료 연출이 진행 중인 경우에만 완료 신호를 반영한다.
        if (!_isPlaying || _isResultReady)
        {
            return;
        }

        _isResultReady = true;
    }

    // 다음 회차에 이전 종료 연출이 남지 않도록 표시 상태를 초기화한다.
    public void ResetPresentation()
    {
        _isPlaying = false;
        _isResultReady = false;

        if (_titleText != null)
        {
            _titleText.text = string.Empty;
        }

        if (_presentationRoot != null &&
            _presentationRoot.activeSelf)
        {
            _presentationRoot.SetActive(false);
        }
    }

    // 연출 제어 오브젝트가 비활성화되면 진행 상태를 초기화한다.
    private void OnDisable()
    {
        if (_isReady)
        {
            ResetPresentation();
        }
    }
}