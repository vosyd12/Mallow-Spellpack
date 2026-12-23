using UnityEngine;
using UnityEngine.SceneManagement;

// 씬 전환 이후에도 백그라운드 진입과 복귀를 감지한다.
public class AppLifecycle : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float _resumeGraceSeconds = 30f;

    private static AppLifecycle _instance;
    private double? _backgroundStartedAt;

    private void Awake()
    {
        // 타이틀을 다시 열어도 기존 인스턴스 하나만 유지한다.
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            // 중복 일시정지 콜백에서도 최초 진입 시각을 보존한다.
            _backgroundStartedAt ??= Time.realtimeSinceStartupAsDouble;
            return;
        }

        // Unity 시작 시 들어오는 최초의 복귀 콜백은 건너뛴다.
        if (!_backgroundStartedAt.HasValue)
        {
            return;
        }

        // 앱이 다시 활성화된 시점에만 타이틀 복귀 여부를 판단한다.
        double elapsed =
            Time.realtimeSinceStartupAsDouble - _backgroundStartedAt.Value;
        _backgroundStartedAt = null;

        if (elapsed >= _resumeGraceSeconds)
        {
            SceneManager.LoadSceneAsync("TitleScene", LoadSceneMode.Single);
        }
    }
}
