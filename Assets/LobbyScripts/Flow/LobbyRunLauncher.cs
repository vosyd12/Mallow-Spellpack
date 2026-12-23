using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class LobbyRunLauncher : MonoBehaviour
{
    private const string IngameSceneName = "IngameScene";

    [SerializeField]
    private LobbyProgression _progression;

    [SerializeField]
    private LobbyWindowController _windowController;

    [SerializeField]
    private PlayableDirector _launchTransition;

    [SerializeField]
    private GameObject _inputBlocker;

    private bool _isLaunching;

    // GAME START에서 성장과 장착을 저장하고 다음 판에 전달한다.
    public void LaunchRun()
    {
        if (_windowController == null)
        {
            Debug.LogError("LobbyWindowController 연결을 확인하세요.", this);
            return;
        }

        // 창이 열리거나 카드를 뽑는 중에는 저장과 출전 연출을 시작하지 않는다.
        if (_isLaunching || _windowController.IsMenuLocked)
        {
            return;
        }

        if (_progression == null ||
            !Application.CanStreamedLevelBeLoaded(IngameSceneName))
        {
            Debug.LogError("로비 성장 컴포넌트와 인게임 씬 등록을 확인하세요.", this);
            return;
        }

        // 연출 연결이 불완전해도 기존 로비에서 출전할 수 있게 한다.
        bool canPlayTransition = _launchTransition != null &&
            _launchTransition.isActiveAndEnabled &&
            _launchTransition.playableAsset != null &&
            _inputBlocker != null;

        if (!canPlayTransition && (_launchTransition != null || _inputBlocker != null))
        {
            Debug.LogWarning("출전 Timeline과 입력 차단 UI 연결을 확인하세요. 연출을 건너뜁니다.", this);
        }

        // 출전 버튼을 누른 순간의 스탯을 값으로 보관해 씬 전환 후 전달한다.
        if (!_progression.SaveForRun(out PlayerState startingState))
        {
            return;
        }

        _isLaunching = true;
        if (canPlayTransition)
        {
            StartCoroutine(PlayLaunchTransition(startingState));
            return;
        }

        LoadIngameScene(startingState);
    }

    // 저장에 성공한 뒤 입력을 막고 페이지가 화면을 덮을 때까지 기다린다.
    private IEnumerator PlayLaunchTransition(PlayerState startingState)
    {
        bool loadStarted = false;
        try
        {
            _inputBlocker.SetActive(true);
            _launchTransition.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            _launchTransition.extrapolationMode = DirectorWrapMode.Hold;
            _launchTransition.time = 0;
            _launchTransition.Play();

            // 마지막 화면을 유지한 채 Timeline 길이만큼 기다린 후 로드를 시작한다.
            yield return new WaitForSecondsRealtime((float)_launchTransition.duration);
            loadStarted = LoadIngameScene(startingState);
        }
        finally
        {
            // 연출이나 로드 시작에 실패한 경우에만 로비 입력을 복구한다.
            if (!loadStarted)
            {
                _isLaunching = false;
                if (_inputBlocker != null)
                {
                    _inputBlocker.SetActive(false);
                }

                if (_launchTransition != null)
                {
                    _launchTransition.Stop();
                }
            }
        }
    }

    // 씬 로드를 시작할 때만 플레이어 초기화 콜백을 등록한다.
    private bool LoadIngameScene(PlayerState startingState)
    {
        SceneManager.sceneLoaded += InitializePlayer;

        bool loadStarted = false;

        try
        {
            loadStarted = SceneManager.LoadSceneAsync(
                IngameSceneName, LoadSceneMode.Single) != null;
            return loadStarted;
        }
        finally
        {
            // 로드가 시작되지 않으면 다음 출전에 이전 콜백이 남지 않게 한다.
            if (!loadStarted)
            {
                SceneManager.sceneLoaded -= InitializePlayer;
                _isLaunching = false;
                Debug.LogError("인게임 씬 로드를 시작하지 못했습니다.", this);
            }
        }

        // 새 전투의 Player에 출전 시점의 스탯을 한 번만 전달한다.
        void InitializePlayer(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
            {
                return;
            }

            // 씬 전환마다 한 번만 실행하고, 이후 로비 복귀에는 관여하지 않는다.
            SceneManager.sceneLoaded -= InitializePlayer;

            if (scene.name != IngameSceneName)
            {
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Player player = root.GetComponentInChildren<Player>();

                if (player != null)
                {
                    player.InitializeRun(startingState);
                    return;
                }
            }

            Debug.LogError("IngameScene에서 Player를 찾지 못했습니다.");
        }
    }
}
