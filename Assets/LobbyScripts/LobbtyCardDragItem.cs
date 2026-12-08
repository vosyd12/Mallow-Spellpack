using UnityEngine;

public class LobbtyCardDragItem : MonoBehaviour
{
    // 드롭 대상이 어떤 카드인지 확인할 때 읽는 고유 ID다.
    public string CardId { get; private set; }

    // 카드 목록이나 장착 칸을 채울 때 표시할 카드의 ID를 지정한다.
    public void Bind(string cardId)
    {
        CardId = cardId;
    }
}