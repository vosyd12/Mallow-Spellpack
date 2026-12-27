using UnityEngine;

// 전투 HUD에 보스 등장 안내와 화면 밖 방향만 표시한다.
public class StageInfo : MonoBehaviour
{
    [SerializeField]
    private GameObject _bossAnnouncementRoot; // 보스 등장 연출 중에만 표시할 안내

    [SerializeField, Header("화면 밖 보스"), Min(1f)]
    private float _bossCrownSize = 80f;     // 왕관 한 변의 UI 크기

    private BossDirectionIndicator _bossDirection;

    // 등장 연출 중에는 기존 보스 안내만 표시한다.
    public void ShowBossIntro()
    {
        _bossAnnouncementRoot.SetActive(true);
    }

    // target은 현재 보스, worldCamera는 화면 밖 방향을 계산할 전투 카메라다.
    public void TrackBoss(Transform target, Camera worldCamera)
    {
        // 등장 안내를 닫고 이후에는 화면 밖 위치만 추적한다.
        _bossAnnouncementRoot.SetActive(false);
        if (_bossDirection == null)
        {
            SafeAreaLayout area = GetComponentInParent<SafeAreaLayout>(); // 왕관을 배치할 안전 영역
            // 안전 영역이 없으면 위치 안내만 생략한다.
            if (area == null)
            {
                Debug.LogWarning("보스 왕관에 사용할 SafeArea가 없습니다.", this);
                return;
            }

            _bossDirection = BossDirectionIndicator.Create(area);
        }

        _bossDirection.Track(target, worldCamera, _bossCrownSize);
    }

    // 전투 종료나 구역 이동 시 안내와 왕관을 함께 숨긴다.
    public void HideBossPresentation()
    {
        // 아직 보스전을 시작하지 않은 경우에는 왕관이 없다.
        if (_bossDirection != null)
        {
            _bossDirection.Hide();
        }

        _bossAnnouncementRoot.SetActive(false);
    }
}
