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

    // 창이 열리는 동안과 카드 뽑기 중에는 메뉴 전환과 출전을 모두 막는다.
    public bool IsMenuLocked =>
        IsDrawLocked || (_selectedIndex >= 0 && _windows[_selectedIndex].Progress < 1f);

    // 로비 진입 시 모든 창을 숨긴다.
    private void Awake()
    {
        foreach (Window window in _windows)
        {
            window.Panel.gameObject.SetActive(false);
        }
    }

    // 하단 메뉴에서 선택한 창을 열고 애니메이션이 끝날 때까지 추가 선택을 막는다.
    // index는 메뉴 버튼에 연결된 창의 배열 인덱스다.
    public void SelectWindow(int index)
    {
        // 같은 프레임에 다른 버튼이 호출돼도 먼저 선택한 창을 유지한다.
        if (IsMenuLocked ||
            index < 0 ||
            index >= _windows.Length ||
            index == _selectedIndex)
        {
            return;
        }

        // 선택 즉시 메뉴와 이전 창을 잠가 다음 Update 전의 입력도 차단한다.
        _selectedIndex = index;
        UpdateInput();

        // 창 뒤의 배경은 메뉴 전환이 끝나도 입력을 받지 않는다.
        if (_backgroundInput != null)
        {
            _backgroundInput.interactable = false;
            _backgroundInput.blocksRaycasts = false;
        }

        Window selected = _windows[index]; // 닫히는 창보다 앞에 표시할 새 창
        selected.Panel.SetAsLastSibling();

        // 활성화 직후 마지막 자세가 보이지 않도록 시작 위치와 크기를 먼저 적용한다.
        ApplyFrame(selected);

        selected.Panel.gameObject.SetActive(true);
    }

    // 뽑기 시작부터 보상 연출이 끝날 때까지 메뉴와 창 조작을 잠근다.
    // locked가 false여도 창이 열리는 중이면 메뉴 잠금은 유지한다.
    public void SetDrawLocked(bool locked)
    {
        IsDrawLocked = locked;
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

    // 창 열림 진행률과 카드 뽑기 상태에 맞춰 메뉴와 창의 입력을 함께 갱신한다.
    private void UpdateInput()
    {
        // 버튼 반동에 필요한 포인터 입력만 받고 실제 클릭은 잠근다.
        bool menuEnabled = !IsMenuLocked; // 하단 메뉴와 출전 버튼의 공통 입력 허용 여부
        _menuInput.interactable = menuEnabled;
        _menuInput.blocksRaycasts = true;

        // i로 각 창을 순회하며 선택된 창만 열림 완료 후 클릭과 드롭을 받게 한다.
        for (int i = 0; i < _windows.Length; i++)
        {
            Window window = _windows[i]; // 입력 상태를 갱신할 창
            bool acceptsInput = menuEnabled && i == _selectedIndex; // 닫히는 창의 입력은 계속 차단한다.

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
