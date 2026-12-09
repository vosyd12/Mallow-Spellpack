using System;
using UnityEngine;

public class LobbyWindowController : MonoBehaviour
{
    [Serializable]
    private class Window
    {
        public RectTransform Origin;
        public RectTransform Panel;
        public CanvasGroup Input;

        [NonSerialized] public float Progress;
    }

    [SerializeField] 
    private Window[] _windows;

    [SerializeField] 
    private CanvasGroup _menuInput;

    [SerializeField] 
    private CanvasGroup _backgroundInput;

    [SerializeField] 
    private AnimationClip _openClip;

    // 로비 배경 위에 놓은 검정 이미지의 CanvasGroup이다.
    [SerializeField] 
    private CanvasGroup _backdropDim;

    [SerializeField, Range(0f, 1f)] 
    private float _maxDimAlpha = 0.35f;

    [SerializeField, Min(0.01f)] 
    private float _dimFadeSeconds = 0.20f;

    private int _selectedIndex = -1;
    private float _dimProgress;
    public bool IsDrawLocked { get; private set; }

    // 로비 진입 시 모든 창을 숨긴다.
    private void Awake()
    {
        foreach (Window window in _windows)
        {
            window.Panel.gameObject.SetActive(false);
        }
    }

    // 마지막으로 누른 메뉴만 열림 목표가 되며, 진행 중 위치에서 곧바로 방향을 바꾼다.
    public void SelectWindow(int index)
    {
        if (IsDrawLocked || 
            index < 0 || 
            index >= _windows.Length || 
            index == _selectedIndex)
        {
            return;
        }

        _selectedIndex = index;

        if (_backgroundInput != null)
        {
            _backgroundInput.interactable = false;
            _backgroundInput.blocksRaycasts = false;
        }

        Window selected = _windows[index];
        selected.Panel.SetAsLastSibling();

        // 다음 프레임 이전에도 배경이나 닫히는 창이 입력을 받지 않게 한다.
        UpdateInput();
        ApplyFrame(selected);

        selected.Panel.gameObject.SetActive(true);
    }

    // 뽑기 시작부터 보상 연출이 끝날 때까지 메뉴와 창 조작을 잠근다.
    public void SetDrawLocked(bool locked)
    {
        IsDrawLocked = locked;
        _menuInput.interactable = !locked;

        UpdateInput();
    }

    // 선택된 창과 닫히는 창이 같은 프레임에 같은 클립을 서로 반대 방향으로 재생한다.
    private void Update()
    {
        for (int i = 0; i < _windows.Length; i++)
        {
            Window window = _windows[i];

            if (!window.Panel.gameObject.activeSelf)
            {
                continue;
            }

            bool isSelected = i == _selectedIndex;
            float delta = Time.unscaledDeltaTime / _openClip.length;

            window.Progress = 
                Mathf.MoveTowards(window.Progress, isSelected ? 1f : 0f, delta);

            ApplyFrame(window);

            if (!isSelected && 
                window.Progress == 0f)
            {
                window.Panel.gameObject.SetActive(false);
            }
        }

        UpdateInput();
        UpdateBackdrop();
    }

    // 에디터에서 만든 크기·투명도 클립을 적용하고 버튼 중심에서 화면 중앙으로 이동한다.
    private void ApplyFrame(Window window)
    {
        _openClip.SampleAnimation(
            window.Panel.gameObject, 
            window.Progress * _openClip.length);

        RectTransform layer = 
            (RectTransform)window.Panel.parent;

        Vector3 origin = 
            layer.InverseTransformPoint(window.Origin.TransformPoint(window.Origin.rect.center));

        float blend = 
            Mathf.SmoothStep(0f, 1f, window.Progress);

        window.Panel.anchoredPosition = Vector2.Lerp(origin, Vector2.zero, blend);
    }

    // 완전히 열린 활성 창만 클릭과 드롭을 받는다.
    private void UpdateInput()
    {
        for (int i = 0; i < _windows.Length; i++)
        {
            Window window = _windows[i];
            bool acceptsInput = 
                i == _selectedIndex && 
                window.Progress == 1f && 
                !IsDrawLocked;


            window.Input.interactable = acceptsInput;
            window.Input.blocksRaycasts = acceptsInput;
        }
    }

    // 선택된 창이 있으면 배경을 어둡게 하고, 마지막 창을 닫으면 밝기를 복원한다.
    private void UpdateBackdrop()
    {
        // 어둡기 레이어가 연결되지 않은 씬에서도 창 전환은 계속 동작한다.
        if (_backdropDim == null)
        {
            return;
        }

        float target = _selectedIndex >= 0 ? 1f : 0f;
        float step = Time.unscaledDeltaTime / _dimFadeSeconds;

        _dimProgress = Mathf.MoveTowards(_dimProgress, target, step);
        _backdropDim.alpha = _maxDimAlpha * _dimProgress;
    }
}
