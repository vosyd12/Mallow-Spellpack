using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// 암전·복구 애니메이션을 실행하고 종료 이벤트 또는 상태로 완료를 확인한다.
public class ScreenTransition : MonoBehaviour
{
    // 위에서 아래로 검은 영역 확장
    private static readonly int CoverState =
        Animator.StringToHash("Base Layer.Cover");

    // 전체가 검은 화면
    private static readonly int RevealState =
        Animator.StringToHash("Base Layer.Reveal");

    private static readonly int RevealUpState =
        Animator.StringToHash("Base Layer.RevealUp");

    private const string TitleSceneName = "TitleScene";
    private const string LobbySceneName = "LobbyScene";

    [SerializeField]
    private Animator _animator;

    [SerializeField, Min(1f)]
    private float _maxWaitDuration = 10f;

    public bool Succeeded { get; private set; }


    private bool _isFinished;

    private bool _isReturningToTitle;

    public IEnumerator Cover()
    {
        yield return PlayTransition(CoverState);
    }

    public IEnumerator Reveal()
    {
        yield return PlayTransition(RevealState);
    }

    private IEnumerator PlayTransition(int state)
    {
        Succeeded = false;
        _isFinished = false;

        if (_animator == null ||
            !_animator.isActiveAndEnabled ||
            _animator.runtimeAnimatorController == null ||
            !_animator.HasState(0, state))
        {
            Debug.LogError("화면 전환 Animator와 상태를 확인해주세요.", this);
            yield break;
        }

        _animator.Play(state, 0, 0f);
        _animator.Update(0f);

        float elapsed = 0f;

        while (elapsed < _maxWaitDuration)
        {
            if (!_animator.isActiveAndEnabled)
            {
                break;
            }

            AnimatorStateInfo info =
                _animator.GetCurrentAnimatorStateInfo(0);

            if (info.fullPathHash != state)
            {
                break;
            }

            if (_isFinished || 
                (!info.loop && info.normalizedTime >= 1f))
            {
                Succeeded = true;
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Debug.LogError("화면 전환이 정상적으로 완료되지 않았습니다.", this);
    }

    // Cover·Reveal 클립 마지막의 Animation Event에서 호출
    public void FinishTransition()
    {
        _isFinished = true;
    }

    public void ReturnToTitle(GameObject resultPanel)
    {
        if (_isReturningToTitle || 
            resultPanel == null)
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(LobbySceneName))
        {
            Debug.LogError("빌드 씬 목록에서 TitleScene을 확인해주세요.", this);
            return;
        }

        // 연속 터치로 타이틀 로드가 중복되지 않게 한다.
        _isReturningToTitle = true;
        StartCoroutine(ReturnToTitleRoutine(resultPanel));
    }

    private IEnumerator ReturnToTitleRoutine(GameObject resultPanel)
    {
        // 검은 화면을 유지한 채 팝업을 닫고 씬을 교체한다.
        DontDestroyOnLoad(gameObject);
        resultPanel.SetActive(false);

        yield return SceneManager.LoadSceneAsync(
            LobbySceneName, LoadSceneMode.Single);

        yield return PlayTransition(RevealUpState);

        // 타이틀 위에 남아 있는 전환 화면과 입력 차단을 정리한다.
        Destroy(gameObject);
    }
}