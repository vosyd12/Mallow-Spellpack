using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayableDirector))]
public class TitleMenu : MonoBehaviour
{
    private const string LobbySceneName = "LobbyScene";
    private const double CoverEnd = 1.5;  // PagePlay에서 화면을 완전히 덮는 시점(초)
    private const double RevealStart = 2; // 로비 화면을 드러내기 시작하는 시점(초)
    private bool _isLoading;

    // PLAY 버튼이 PagePlay를 시작한 뒤 PlayConfirm의 신호가 한 번 호출한다.
    public void Play()
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        StartCoroutine(OpenLobby());
    }

    // 타이틀의 전환 화면만 씬 경계에서 유지하고 로비를 드러낸 뒤 제거한다.
    private IEnumerator OpenLobby()
    {
        PlayableDirector director = GetComponent<PlayableDirector>();
        while (director.state == PlayState.Playing && director.time < CoverEnd)
        {
            yield return null;
        }

        director.Pause();
        double coveredAt = Time.realtimeSinceStartupAsDouble;
        DontDestroyOnLoad(gameObject);

        try
        {
            yield return SceneManager.LoadSceneAsync(LobbySceneName, LoadSceneMode.Single);
            if (SceneManager.GetActiveScene().name != LobbySceneName)
            {
                yield break;
            }

            // 로딩을 0.5초 유지 구간에 포함하고 느린 기기에서도 마지막 1초는 보장한다.
            double elapsed = Time.realtimeSinceStartupAsDouble - coveredAt;
            director.time = System.Math.Min(CoverEnd + elapsed, RevealStart);
            director.Resume();
            yield return new WaitForSecondsRealtime((float)(director.duration - director.time));
        }
        finally
        {
            Destroy(gameObject);
        }
    }
}
