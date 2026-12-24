using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Animation))]
public class LobbyCardDrawPanel : MonoBehaviour
{
    [SerializeField] private MenuVolumePulse _menuPulse; // 성공 시 재생할 로비 카메라의 로컬 볼륨

    [Serializable]
    private class CardSlot
    {
        public Image Icon;
        public TMP_Text Label;

        // 이 슬롯의 카드를 선택했을 때 목록 버튼으로 날아가는 클립이다.
        public AnimationClip CollectClip;
    }

    private enum DrawState
    {
        Ready,      // 대기
        Opening,    // 카드 등장
        Choosing,   // 카드 선택
        Collecting  // 카드 선택 연출
    }

    private const int CardCount = 3;

    [SerializeField] 
    private LobbyProgression _progression;

    [SerializeField] 
    private LobbyWindowController _windowController;

    [SerializeField] 
    private GameObject _cardRoot;

    [SerializeField] 
    private CanvasGroup _cardInput;

    [SerializeField] 
    private CardSlot[] _slots;

    [SerializeField] 
    private Button _drawButton;

    [SerializeField] 
    private TMP_Text _costText;

    [SerializeField] 
    private TMP_Text _shortageText;

    [SerializeField] 
    private AnimationClip _openClip;

    [SerializeField] 
    private Animation _cardListButtonAnimation;

    [SerializeField] 
    private AnimationClip _pulseClip;

    [SerializeField] 
    private CanvasGroup[] _candidateVisuals;

    [SerializeField] 
    private RectTransform[] _cardPositions;

    [SerializeField] 
    private RectTransform _listButton;

    [SerializeField] 
    private RectTransform _light;

    [SerializeField] 
    private RectTransform _flightProgress;
    private Vector3 _flightStart;
    private Animation _cardAnimation;
    private DrawState _state;

    // 카드 연출에 사용할 Animation을 준비하고 후보 화면을 숨긴다.
    private void Awake()
    {
        _cardAnimation = GetComponent<Animation>();
        _cardRoot.SetActive(false);
    }

    private void OnEnable()
    {
        _progression.Changed += RefreshDrawButton;
        RefreshDrawButton();
    }

    // 성장 정보의 Awake가 모두 실행된 뒤 처음 포인트와 후보 상태를 읽는다.
    private void Start() => RefreshDrawButton();

    private void OnDisable()
    {
        _progression.Changed -= RefreshDrawButton;
    }

    // 뽑기 버튼을 누르면 포인트를 차감하고 카드 3장을 띄운다.
    public void StartDraw()
    {
        if (_state != DrawState.Ready)
        {
            return;
        }

        // 연출 설정이 빠진 상태에서 포인트가 먼저 차감되지 않도록 검사한다.
        if (_slots.Length != CardCount || !IsRegistered(_openClip))
        {
            Debug.LogError("카드 슬롯 3개와 등장 클립을 확인하세요.", this);
            return;
        }

        foreach (CardSlot slot in _slots)
        {
            if (!IsRegistered(slot.CollectClip))
            {
                Debug.LogError("슬롯별 획득 클립을 Animation에 등록하세요.", this);
                return;
            }
        }

        if (!_progression.TryBeginCardDraw(out var candidates))
        {
            RefreshDrawButton();
            return;
        }

        _state = DrawState.Opening;
        _windowController.SetDrawLocked(true);
        _cardInput.interactable = false;

        for (int i = 0; i < CardCount; i++)
        {
            _candidateVisuals[i].alpha = 1f;
            _slots[i].Icon.sprite = candidates[i].Icon;
            _slots[i].Label.text = 
                $"{candidates[i].DisplayName}\n{candidates[i].FormatBonus(1)}";
        }

        _cardRoot.SetActive(true);
        RefreshDrawButton();

        _cardAnimation.Play(_openClip.name);
    }

    // 등장 클립 끝의 Animation Event에서 카드 선택을 연다.
    public void FinishOpening()
    {
        if (_state == DrawState.Opening)
        {
            _state = DrawState.Choosing;
            _cardInput.interactable = true;
        }
    }

    // 선택한 카드의 획득을 확정한 뒤 해당 슬롯의 연출을 재생한다.
    public void ChooseCard(int index)
    {
        if (_state != DrawState.Choosing ||
            index < 0 || 
            index >= CardCount ||
            !_progression.TryChooseDrawCard(index))
        {
            return;
        }

        // 저장 또는 획득이 확정된 경우에만 화면에 빛을 더한다.
        _menuPulse.Play();

        _state = DrawState.Collecting;
        _flightStart = _cardPositions[index].position;
        _light.position = _flightStart;

        for (int i = 0; i < CardCount; i++)
        {
            _candidateVisuals[i].alpha = i == index ? 1f : 0f;
        }

        _cardInput.interactable = false;
        _cardAnimation.Play(_slots[index].CollectClip.name);
    }

    // 빛이 카드 목록 버튼에 닿는 프레임에서 버튼 반동을 시작한다.
    public void OnCardArrived()
    {
        if (_state == DrawState.Collecting)
        {
            _cardListButtonAnimation.Play(_pulseClip.name);
        }
    }

    // 획득 클립이 끝나면 후보를 숨기고 로비 메뉴를 다시 연다.
    public void FinishCollection()
    {
        if (_state != DrawState.Collecting)
        {
            return;
        }

        _state = DrawState.Ready;
        _cardRoot.SetActive(false);
        _windowController.SetDrawLocked(false);

        RefreshDrawButton();
    }

    // 잔액에 따라 부족한 포인트와 뽑기 버튼 상태를 갱신한다.
    private void RefreshDrawButton()
    {
        int cost = _progression.CardDrawCost;
        int shortage = 
            Mathf.Max(0, cost - _progression.AvailablePoints);

        _costText.text = 
            $"{cost}포인트";

        _shortageText.text = 
            shortage > 0 ? $"{shortage}포인트 부족" : "";

        _drawButton.interactable = 
            _state == DrawState.Ready && 
            shortage == 0 
            && _progression.HasDrawPool;
    }

    // 클립의 비행 진행도를 읽어 화면 크기가 달라져도 목록 버튼 중심에 도착하게 한다.
    private void LateUpdate()
    {
        if (_state == DrawState.Collecting)
        {
            Vector3 destination = 
                _listButton.TransformPoint(_listButton.rect.center);

            _light.position = 
                Vector3.Lerp(_flightStart, destination, _flightProgress.localPosition.x);
        }
    }

    // 모든 유료 연출이 Animation 컴포넌트에 연결되어 있는지 확인한다.
    private bool IsRegistered(AnimationClip clip)
    {
        return clip != null && _cardAnimation.GetClip(clip.name) == clip;
    }
}
