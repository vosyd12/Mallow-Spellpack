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
        LobbtyCardDragItem card = GetCardFromList(eventData);

        bool canEquip = card != null &&
            _progression.CanEquipCard(_slotIndex, card.CardId);

        _validDropOutline.SetActive(canEquip);
    }

    // 드래그가 슬롯을 벗어나면 외곽선을 숨긴다.
    public void OnPointerExit(PointerEventData eventData)
    {
        _validDropOutline.SetActive(false);
    }

    // 목록에서 놓은 카드를 장착하고, 찬 슬롯이면 교체 연출을 재생한다.
    public void OnDrop(PointerEventData eventData)
    {
        _validDropOutline.SetActive(false);

        LobbtyCardDragItem card = GetCardFromList(eventData);

        if (card == null)
        {
            return;
        }

        bool wasOccupied = _cardView.gameObject.activeSelf;

        if (_progression.TryEquipCard(_slotIndex, card.CardId) &&
            wasOccupied &&
            _replaceAnimation != null)
        {
            _replaceAnimation.Play();
        }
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
    }

    // 장착 칸에서 시작한 드래그는 목록에 놓았을 때만 해제할 수 있다.
    private static LobbtyCardDragItem GetCardFromList(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null ||
            !eventData.pointerDrag.TryGetComponent(out LobbyCardDragHandle drag) || !drag.IsCardDrag)
        {
            return null;
        }

        LobbtyCardDragItem card =
            eventData.pointerDrag.GetComponentInParent<LobbtyCardDragItem>();

        if (card == null || 
            card.GetComponentInParent<LobbyCardSlot>() != null)
        {
            return null;
        }

        return card;
    }
}