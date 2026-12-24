using UnityEngine;
using UnityEngine.Rendering;

// 타이틀과 로비에서 입력을 확정했을 때 카메라 주변의 로컬 볼륨을 잠깐 켠다.
[RequireComponent(typeof(Volume))]
public sealed class MenuVolumePulse : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _peak = 0.45f; // 시작 순간의 프로필 혼합 비율
    [SerializeField, Min(0.01f)] private float _duration = 0.35f; // 감쇠에 걸리는 실제 시간(초)
    private Volume _volume; // 같은 오브젝트의 메뉴 전용 후처리
    private float _remaining; // 재생 요청마다 초기화하고 종료 시 0으로 만드는 남은 초

    // 씬에 배치한 로컬 볼륨을 캐시한다.
    private void Awake()
    {
        _volume = GetComponent<Volume>();
    }

    // PLAY 버튼 또는 강화·카드 획득 성공 시 중첩 없이 다시 시작한다.
    public void Play()
    {
        _remaining = _duration;
        _volume.weight = _peak;
    }

    // 전투 시간 배율과 무관하게 화면 밝기를 원래대로 돌린다.
    private void Update()
    {
        // 대기 중에는 볼륨에 값을 쓰지 않는다.
        if (_remaining <= 0f)
        {
            return;
        }

        // 마지막 프레임에는 정확히 0으로 복귀한다.
        _remaining = Mathf.Max(0f, _remaining - Time.unscaledDeltaTime);
        float ratio = _remaining / _duration; // 실제 남은 시간의 비율
        _volume.weight = _peak * ratio * ratio;
    }

    // 연출 중 비활성화되어도 다음 화면에 밝기가 남지 않게 한다.
    private void OnDisable()
    {
        _remaining = 0f;
        _volume.weight = 0f;
    }
}
