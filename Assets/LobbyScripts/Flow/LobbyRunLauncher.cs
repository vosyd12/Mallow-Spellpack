using UnityEngine;
using UnityEngine.SceneManagement;

public class LobbyRunLauncher : MonoBehaviour
{
    private const string IngameSceneName = "IngameScene";

    [SerializeField]
    private LobbyProgression _progression;

    [SerializeField] private LobbyWindowController _windowController;
    private bool _isLaunching;

    // GAME START에서 성장과 장착을 저장하고 다음 판에 전달한다.
    public void LaunchRun()
    {
        if (_isLaunching || _windowController.IsDrawLocked)
        {
            return;
        }

        if (_progression == null ||
            !Application.CanStreamedLevelBeLoaded(IngameSceneName))
        {
            Debug.LogError("로비 성장 컴포넌트와 인게임 씬 등록을 확인하세요.", this);
            return;
        }

        // 출전 버튼을 누른 순간의 스탯을 값으로 보관해 씬 전환 후 전달한다.
        if (!_progression.SaveForRun(out PlayerState startingState))
        {
            return;
        }

        _isLaunching = true;
        SceneManager.sceneLoaded += InitializePlayer;

        bool loadStarted = false;

        try
        {
            loadStarted = SceneManager.LoadSceneAsync(
                IngameSceneName, LoadSceneMode.Single) != null;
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