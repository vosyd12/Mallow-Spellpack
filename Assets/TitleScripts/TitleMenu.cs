using UnityEngine;
using UnityEngine.SceneManagement;

// 타이틀의 PLAY 버튼 입력을 인게임 씬 전환으로 연결한다.
public class TitleMenu : MonoBehaviour
{
    private AsyncOperation _sceneLoad;

    public void Play()
    {
        // 씬 로드가 시작된 후의 연속 터치는 무시한다.
        if(_sceneLoad != null)
        {
            return;
        }

        _sceneLoad = SceneManager.LoadSceneAsync("IngameScene");
    }
}
