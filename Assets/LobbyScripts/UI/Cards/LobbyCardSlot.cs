using UnityEngine;
using UnityEngine.EventSystems;

public class LobbyCardSlot : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IDropHandler
{
    [SerializeField] 
    private LobbyProgression _progression;

    // Inspector에서 세 슬롯에 각각 0, 1, 2를 지정한다.
    [SerializeField, Range(0, 2)] 
    private int _slotIndex;

    [SerializeField] 
    private LobbyCardView _cardView;

    [SerializeField] 
    private GameObject _validDropOutline;

    [SerializeField] 
    private Animation _replaceAnimation;

    // 유효한 드롭이 확정됐을 때 슬롯의 발광 효과를 재생한다.
    [SerializeField]
    private Animation _equipFeedback;

    // 슬롯 전체에서 장착된 카드를 집을 수 있도록 슬롯 부모에 둔 입력 컴포넌트다.
    [SerializeField]
    private LobbyCardDragHandle _slotDragHandle;

    public int SlotIndex => _slotIndex;

    // 창이 열릴 때 장착 카드와 외곽선 상태를 갱신한다.
    private void OnEnable()
    {
        _progression.Changed += Refresh;
        _validDropOutline.SetActive(false);
        Refresh();
    }

    private void OnDisable()
    {
        _progression.Changed -= Refresh;
        _validDropOutline.SetActive(false);
    }

    // 놓을 수 있는 카드가 슬롯 위에 올라왔을 때만 외곽선을 표시한다.
    public void OnPointerEnter(PointerEventData eventData)
    {
        LobbtyCardDragItem card = GetDraggedCard(eventData, out _);
        bool canEquip = false;

        // 목록에서 가져온 카드와 이미 장착된 카드는 허용되는 대상이 다르다.
        if (card != null)
        {
            LobbyCardSlot sourceSlot = card.GetComponentInParent<LobbyCardSlot>();
            canEquip = sourceSlot == null
                ? _progression.CanEquipCard(_slotIndex, card.CardId)
                : _progression.CanMoveEquippedCard(sourceSlot.SlotIndex, _slotIndex, card.CardId);
        }

        _validDropOutline.SetActive(canEquip);
    }

    // 드래그가 슬롯을 벗어나면 외곽선을 숨긴다.
    public void OnPointerExit(PointerEventData eventData)
    {
        _validDropOutline.SetActive(false);
    }

    // 유효한 드롭이면 장착을 즉시 확정하고 슬롯에 성공 효과를 표시한다.
    public void OnDrop(PointerEventData eventData)
    {
        _validDropOutline.SetActive(false);

        LobbtyCardDragItem card = GetDraggedCard(eventData, out LobbyCardDragHandle drag);
        // 유효한 카드 드래그가 아니면 슬롯을 갱신하지 않는다.
        if (card == null)
        {
            return;
        }

        LobbyCardSlot sourceSlot = card.GetComponentInParent<LobbyCardSlot>();
        bool equipped = sourceSlot == null
            ? _progression.TryEquipCard(_slotIndex, card.CardId)
            : _progression.TryMoveEquippedCard(sourceSlot.SlotIndex, _slotIndex, card.CardId);

        // 놓는 순간 장착 조건을 충족하지 못하면 미리보기를 출발점으로 돌려보낸다.
        if (!equipped)
        {
            return;
        }

        drag.CompleteDrop();
        PlayFeedback(_replaceAnimation);
        PlayFeedback(_equipFeedback);
    }

    // 현재 장착 카드를 표시하고, 빈칸이면 카드 그림만 숨긴다.
    private void Refresh()
    {
        bool hasCard = _progression.TryGetEquippedCard(
            _slotIndex, out LobbyCardDefinition definition, out int level);

        if (hasCard)
        {
            _cardView.Bind(definition, level);
        }

        _cardView.gameObject.SetActive(hasCard);

        // 빈 슬롯은 드롭만 받고, 카드가 있을 때만 슬롯 전체에서 드래그를 시작한다.
        if (_slotDragHandle != null)
        {
            _slotDragHandle.enabled = hasCard;
        }
    }

    // 실제 카드 드래그에서 카드 ID를 가진 컴포넌트와 미리보기 핸들을 얻는다.
    private static LobbtyCardDragItem GetDraggedCard(PointerEventData eventData, out LobbyCardDragHandle drag)
    {
        drag = null;
        // 목록 스크롤과 종료된 드래그는 슬롯 입력에서 제외한다.
        if (eventData.pointerDrag == null ||
            !eventData.pointerDrag.TryGetComponent(out drag) || !drag.IsCardDrag)
        {
            return null;
        }

        return eventData.pointerDrag.GetComponentInParent<LobbtyCardDragItem>();
    }

    // 연결된 효과를 처음부터 재생한다.
    private static void PlayFeedback(Animation feedback)
    {
        // 클립 연결이 없어도 이미 확정된 장착은 유지한다.
        if (feedback == null || feedback.clip == null)
        {
            return;
        }

        feedback.Stop();
        feedback.Play();
    }
}
