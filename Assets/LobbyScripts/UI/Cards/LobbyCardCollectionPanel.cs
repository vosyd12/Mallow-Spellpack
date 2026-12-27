using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class LobbyCardCollectionPanel : MonoBehaviour, IDropHandler
{
    [SerializeField] 
    private LobbyProgression _progression;

    [SerializeField] 
    private Transform _listContent;

    [SerializeField] 
    private LobbyCardView _cardPrefab;

    [SerializeField] 
    private GameObject _emptyMessage;

    [SerializeField]
    private Animation _unequipFeedback;

    private readonly List<LobbyCardView> _cardViews = new();

    // 목록이 열릴 때 저장된 카드와 현재 레벨을 표시한다.
    private void OnEnable()
    {
        _progression.Changed += RefreshOwnedCards;
        RefreshOwnedCards();
    }

    // 닫힌 목록은 화면 갱신을 중단한다.
    private void OnDisable() => _progression.Changed -= RefreshOwnedCards;

    // cardId를 가장 앞의 빈칸에 장착한다. 빈칸이 없으면 기존 장착 조합을 그대로 둔다.
    internal void EquipFirstEmpty(string cardId)
    {
        // 소유 목록과 장착 칸은 같은 카드 창 아래에 있다.
        LobbyCardSlot first = null; // 빈칸 중 번호가 가장 작은 슬롯
        foreach (var slot in transform.parent.GetComponentsInChildren<LobbyCardSlot>()) // 열린 창에 표시된 칸
        {
            if ((first == null || slot.SlotIndex < first.SlotIndex) &&
                !_progression.TryGetEquippedCard(slot.SlotIndex, out _, out _))
            {
                first = slot;
            }
        }

        // 실제 장착 규칙과 피드백은 드롭과 같은 경로를 사용한다.
        if (first != null)
        {
            first.TryEquip(cardId, null);
        }
    }

    // 장착 카드를 목록에 놓으면 슬롯을 비우고 해제 성공 효과를 재생한다.
    public void OnDrop(PointerEventData eventData)
    {
        // 목록 스크롤과 카드 드래그를 구분한다.
        GameObject source = eventData.pointerDrag;

        if (source == null ||
            !source.TryGetComponent(out LobbyCardDragHandle drag) ||
            !drag.IsCardDrag)
        {
            return;
        }

        // 슬롯에서 집은 카드만 목록에 놓아 장착을 해제할 수 있다.
        LobbyCardSlot slot = source.GetComponentInParent<LobbyCardSlot>();

        if (slot == null || 
            !source.TryGetComponent(out LobbtyCardDragItem card))
        {
            return;
        }

        // 해제에 실패하면 슬롯을 유지하고 미리보기는 기존 복귀 처리를 따른다.
        if (!_progression.TryUnequipCard(slot.SlotIndex, card.CardId))
        {
            return;
        }

        // 슬롯 표시가 갱신된 뒤 목록에서 해제 성공을 보여준다.
        if (_unequipFeedback != null && 
            _unequipFeedback.clip != null)
        {
            _unequipFeedback.Stop();
            _unequipFeedback.Play();
        }
    }

    // 기존 UI를 다시 사용하고 보유한 카드 수가 늘어난 만큼만 행을 생성한다.
    private void RefreshOwnedCards()
    {
        int visibleCount = 0;

        foreach (OwnedLobbyCard ownedCard in _progression.OwnedCards)
        {
            if (!_progression.TryGetCardDefinition(
                ownedCard.CardId, out LobbyCardDefinition definition))
            {
                continue;
            }

            if (visibleCount == _cardViews.Count)
            {
                _cardViews.Add(Instantiate(_cardPrefab, _listContent));
            }

            LobbyCardView view = _cardViews[visibleCount];

            view.Bind(definition, ownedCard.Level);
            view.gameObject.SetActive(true);
            visibleCount++;
        }

        for (int i = visibleCount; i < _cardViews.Count; i++)
        {
            _cardViews[i].gameObject.SetActive(false);
        }

        _emptyMessage.SetActive(visibleCount == 0);
    }
}
