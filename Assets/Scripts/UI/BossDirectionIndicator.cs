using UnityEngine;
using UnityEngine.UI;

// 카메라가 이동한 뒤 화면 밖 보스의 방향에만 왕관을 그린다.
[DefaultExecutionOrder(100)]
public sealed class BossDirectionIndicator : MonoBehaviour
{
    private const float EdgeGap = 16f;       // 안전 영역과 왕관 사이 여백
    private const float TopHud = 300f;       // 레벨 패널과 보스 타이머 영역
    private const float BottomHud = 205f;    // 하단 스킬 슬롯 상단까지의 높이

    private RectTransform _safeArea;
    private Camera _camera;
    private Transform _target;
    private Graphic _icon;

    // SafeArea 바로 아래에 한 번 만들어 기존 HUD의 개별 배율을 상속하지 않는다.
    public static BossDirectionIndicator Create(SafeAreaLayout safeArea)
    {
        GameObject icon = new GameObject("BossDirectionIndicator",
            typeof(RectTransform), typeof(CanvasRenderer),
            typeof(BossCrownGraphic), typeof(BossDirectionIndicator));
        icon.layer = safeArea.gameObject.layer;
        BossDirectionIndicator view = icon.GetComponent<BossDirectionIndicator>();
        view._safeArea = (RectTransform)safeArea.transform;
        view._icon = icon.GetComponent<BossCrownGraphic>();
        view._icon.rectTransform.SetParent(view._safeArea, false);
        view._icon.raycastTarget = false;
        view._icon.enabled = false;
        return view;
    }

    // 카메라 복귀 후 이번 보스만 추적한다.
    public void Track(Transform target, Camera worldCamera, float size)
    {
        _target = target;
        _camera = worldCamera;
        _icon.rectTransform.sizeDelta = Vector2.one * size;
        gameObject.SetActive(true);
    }

    // 사망과 시간 초과, 스테이지 전환에서 이전 대상을 해제한다.
    public void Hide()
    {
        _target = null;
        _camera = null;
        _icon.enabled = false;
        gameObject.SetActive(false);
    }

    // 카메라가 맵 경계에서 멈춰도 실제 화면에 들어온 보스는 표시하지 않는다.
    private void LateUpdate()
    {
        if (_target == null || !_target.gameObject.activeInHierarchy || _camera == null)
        {
            Hide();
            return;
        }

        Vector3 screen = _camera.WorldToScreenPoint(_target.position);
        bool visible = screen.z > 0f && !_camera.pixelRect.Contains(screen);
        // 추적은 유지하고 화면을 나가거나 들어올 때만 왕관을 켜고 끈다.
        if (_icon.enabled != visible)
        {
            _icon.enabled = visible;
        }

        // 현재 HUD는 Screen Space Overlay이므로 UI 변환 카메라는 비워 둔다.
        if (!visible || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _safeArea, screen, null, out Vector2 point))
        {
            return;
        }

        Rect area = _safeArea.rect;
        float inset = _icon.rectTransform.rect.width * 0.5f + EdgeGap;
        float top = Mathf.Min(TopHud, area.height * 0.35f);
        float bottom = Mathf.Min(BottomHud, area.height * 0.30f);
        Vector2 center = new Vector2(0f, (bottom - top) * 0.5f);
        Vector2 half = new Vector2(area.width, area.height - top - bottom) * 0.5f;
        half = Vector2.Max(Vector2.one, half - Vector2.one * inset);

        // 전투 영역 중심에서 보스까지의 선과 안전 영역 안쪽 경계의 교점을 구한다.
        Vector2 direction = point - area.center - center;
        float ratio = Mathf.Max(Mathf.Abs(direction.x) / half.x, Mathf.Abs(direction.y) / half.y);
        _icon.rectTransform.anchoredPosition = center + direction / Mathf.Max(1f, ratio);
    }
}
