using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class LobbyCardCollectionPanel : MonoBehaviour, IDropHandler
{
    [SerializeField] private LobbyProgression _progression;
    [SerializeField] private Transform _listContent;
    [SerializeField] private LobbyCardView _cardPrefab;
    [SerializeField] private GameObject _emptyMessage;

    private readonly List<LobbyCardView> _cardViews = new();

    // 목록이 열릴 때 저장된 카드와 현재 레벨을 표시한다.
    private void OnEnable()
    {
        _progression.Changed += RefreshOwnedCards;
        RefreshOwnedCards();
    }

    // 닫힌 목록은 화면 갱신을 중단한다.
    private void OnDisable() => _progression.Changed -= RefreshOwnedCards;

    // 카드 목록의 스크롤 영역에 장착 카드를 놓았을 때만 슬롯을 비운다.
    public void OnDrop(PointerEventData eventData)
    {
        GameObject source = eventData.pointerDrag;
        if (source == null || !source.TryGetComponent(out LobbyCardDragHandle drag) || !drag.IsCardDrag)
        {
            return;
        }

        LobbyCardSlot slot = source.GetComponentInParent<LobbyCardSlot>();
        if (slot != null && source.TryGetComponent(out LobbtyCardDragItem card))
        {
            _progression.TryUnequipCard(slot.SlotIndex, card.CardId);
        }
    }

    // 기존 UI를 다시 사용하고 보유한 카드 수가 늘어난 만큼만 행을 생성한다.
    private void RefreshOwnedCards()
    {
        int visibleCount = 0;
        foreach (OwnedLobbyCard ownedCard in _progression.OwnedCards)
        {
            if (!_progression.TryGetCardDefinition(ownedCard.CardId, out LobbyCardDefinition definition))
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
