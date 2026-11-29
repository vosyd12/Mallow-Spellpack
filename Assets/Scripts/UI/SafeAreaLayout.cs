using UnityEngine;
using DeviceScreen = UnityEngine.Device.Screen;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
// 기기 Safe Area를 Canvas 내부의 정규화된 앵커로 변환한다.
public sealed class SafeAreaLayout : MonoBehaviour
{
    private RectTransform _rectTransform;
    private DrivenRectTransformTracker _tracker;

    private void OnEnable()
    {
        _rectTransform = (RectTransform)transform;
        // 시뮬레이터에서 계산한 기기별 앵커를 씬에 저장하지 않는다.
        _tracker.Add(this, _rectTransform, DrivenTransformProperties.Anchors);
        Canvas.preWillRenderCanvases += ApplySafeArea;
        ApplySafeArea();
    }

    private void OnDisable()
    {
        Canvas.preWillRenderCanvases -= ApplySafeArea;
        _tracker.Clear();
    }

    private void ApplySafeArea()
    {
        Rect area = DeviceScreen.safeArea;
        Vector2 screen = new Vector2(DeviceScreen.width, DeviceScreen.height);
        if (screen.x <= 0 || screen.y <= 0 || area.width <= 0 || area.height <= 0)
        {
            return;
        }

        // 전체 화면 Canvas의 직계 자식이므로 화면 픽셀을 정규화한 값이 앵커다.
        Vector2 min = area.min / screen;
        Vector2 max = area.max / screen;
        if (_rectTransform.anchorMin != min || _rectTransform.anchorMax != max)
        {
            _rectTransform.anchorMin = min;
            _rectTransform.anchorMax = max;
        }
    }
}
