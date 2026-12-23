using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

// 새 씬의 첫 화면을 덮고 진입 Timeline이 끝나면 입력을 돌려준다.
public class SceneTransitionEffect : MonoBehaviour
{
    [SerializeField]
    private PlayableDirector _revealDirector;

    [SerializeField]
    private CanvasGroup _transitionCanvas;

    [SerializeField]
    private bool _playOnStart = true;

    private bool _isPlaying;

    // 첫 프레임에서 로딩 직후의 화면이 먼저 보이지 않게 한다.
    private void Awake()
    {
        if (_transitionCanvas == null || _revealDirector == null ||
            _revealDirector.playableAsset == null)
        {
            Debug.LogError("진입 Timeline과 전환 CanvasGroup을 연결하세요.", this);
            enabled = false;
            return;
        }

        SetVisible(_playOnStart);
    }

    // 씬 진입 시 한 번만 자동 재생한다.
    private void Start()
    {
        if (_playOnStart)
        {
            PlayReveal();
        }
    }

    // 외부 호출과 자동 재생이 겹치지 않게 한다.
    public void PlayReveal()
    {
        if (!isActiveAndEnabled || _isPlaying)
        {
            return;
        }

        StartCoroutine(PlayRevealRoutine());
    }

    // 시간 배율과 무관하게 재생하고 마지막 프레임에서 입력을 복구한다.
    private IEnumerator PlayRevealRoutine()
    {
        _isPlaying = true;
        SetVisible(true);
        _revealDirector.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
        _revealDirector.extrapolationMode = DirectorWrapMode.Hold;
        _revealDirector.time = 0;
        _revealDirector.Play();
        yield return new WaitForSecondsRealtime((float)_revealDirector.duration);
        FinishReveal();
    }

    // 연출 도중 비활성화되어도 투명한 UI가 입력을 막지 않게 한다.
    private void OnDisable()
    {
        StopAllCoroutines();
        FinishReveal();
    }

    // 화면을 먼저 숨겨 Timeline 초기 상태가 노출되지 않게 한다.
    private void FinishReveal()
    {
        if (_transitionCanvas != null)
        {
            SetVisible(false);
        }

        if (_isPlaying && _revealDirector != null)
        {
            _revealDirector.Stop();
        }

        _isPlaying = false;
    }

    // 최상단 투명 Image가 전환 중에만 포인터 입력을 받는다.
    private void SetVisible(bool visible)
    {
        _transitionCanvas.alpha = visible ? 1f : 0f;
        _transitionCanvas.blocksRaycasts = visible;
        _transitionCanvas.interactable = false;
    }
}
