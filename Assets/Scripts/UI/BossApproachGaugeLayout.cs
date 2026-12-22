using UnityEngine;
using DeviceScreen = UnityEngine.Device.Screen;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
// 세로 화면에서 왼쪽 보스 게이지 전체를 SafeArea와 HUD 사이에 맞춘다.
public sealed class BossApproachGaugeLayout : MonoBehaviour
{
    [SerializeField] private RectTransform _bar;
    [SerializeField] private RectTransform _crown;
    [SerializeField] private RectTransform _levelPanel;
    [SerializeField] private RectTransform _skillBar;
    [SerializeField, Min(0f)] private float _edgeGap = 16f;
    [SerializeField, Min(0f)] private float _hudGap = 12f;

    private readonly Vector3[] _corners = new Vector3[4];
    private DrivenRectTransformTracker _tracker;
    private RectTransform _gauge;
    private RectTransform _safeArea;
    private Vector2 _designPosition;
    private Vector3 _designScale;
    private Bounds _designBounds;

    private void OnEnable()
    {
        _gauge = (RectTransform)transform;
        _safeArea = _gauge.parent as RectTransform;
        if (_safeArea == null || _bar == null || _crown == null)
        {
            return;
        }

        _designPosition = _gauge.anchoredPosition;
        _designScale = _gauge.localScale;
        _designBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_gauge, _bar);
        _designBounds.Encapsulate(RectTransformUtility.CalculateRelativeRectTransformBounds(_gauge, _crown));

        // 기기별 배치와 배율을 씬에 저장하지 않는다.
        _tracker.Add(this, _gauge, DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.Scale);
        Canvas.willRenderCanvases += FitGauge;
        FitGauge();
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= FitGauge;
        if (_gauge != null && _safeArea != null && _bar != null && _crown != null)
        {
            SetLayout(_designPosition, _designScale);
        }
        _tracker.Clear();
    }

    private void FitGauge()
    {
        if (DeviceScreen.width > DeviceScreen.height)
        {
            SetLayout(_designPosition, _designScale);
            return;
        }

        Rect safe = _safeArea.rect;
        Vector2 size = Vector2.Scale(_designBounds.size, _designScale);
        if (safe.width <= 0f || safe.height <= 0f || size.x <= 0f || size.y <= 0f)
        {
            return;
        }

        float left = safe.xMin + Mathf.Max(_edgeGap, _designPosition.x + _designBounds.min.x * _designScale.x);
        float top = safe.yMax + Mathf.Min(-_edgeGap, _designPosition.y + _designBounds.max.y * _designScale.y);
        float bottom = safe.yMin + _edgeGap;

        if (_levelPanel != null && _levelPanel.gameObject.activeInHierarchy)
        {
            top = Mathf.Min(top, GetSafeAreaRect(_levelPanel).yMin - _hudGap);
        }

        float widthLimit = (safe.xMax - _edgeGap - left) / size.x;
        float scale = Mathf.Clamp01(Mathf.Min(widthLimit, (top - bottom) / size.y));
        if (_skillBar != null && _skillBar.gameObject.activeInHierarchy)
        {
            Rect skills = GetSafeAreaRect(_skillBar);
            float right = left + size.x * scale;
            float gaugeBottom = top - size.y * scale;
            if (right > skills.xMin - _hudGap && left < skills.xMax + _hudGap &&
                gaugeBottom < skills.yMax + _hudGap && top > skills.yMin - _hudGap)
            {
                // 스킬 바 옆 또는 위에 들어가는 크기 중 더 읽기 쉬운 크기를 사용한다.
                float beside = (skills.xMin - _hudGap - left) / size.x;
                float above = (top - Mathf.Max(bottom, skills.yMax + _hudGap)) / size.y;
                scale = Mathf.Clamp(Mathf.Max(beside, above), 0f, scale);
            }
        }

        Vector3 localScale = new Vector3(_designScale.x * scale, _designScale.y * scale, _designScale.z);
        Vector2 position = new Vector2(
            left - safe.xMin - _designBounds.min.x * localScale.x,
            top - safe.yMax - _designBounds.max.y * localScale.y);
        SetLayout(position, localScale);
    }

    private void SetLayout(Vector2 position, Vector3 localScale)
    {
        if (_gauge.localScale != localScale)
        {
            _gauge.localScale = localScale;
        }
        if (_gauge.anchoredPosition != position)
        {
            _gauge.anchoredPosition = position;
        }
    }

    private Rect GetSafeAreaRect(RectTransform target)
    {
        target.GetWorldCorners(_corners);
        Vector2 min = _safeArea.InverseTransformPoint(_corners[0]);
        Vector2 max = min;
        for (int i = 1; i < _corners.Length; i++)
        {
            Vector2 point = _safeArea.InverseTransformPoint(_corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
