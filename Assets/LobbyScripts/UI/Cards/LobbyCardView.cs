using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyCardView : MonoBehaviour
{
    [SerializeField] 
    private Image _icon;

    [SerializeField] 
    private TMP_Text _nameText;

    [SerializeField] 
    private TMP_Text _levelText;

    [SerializeField]
    private LobbtyCardDragItem _dragItem;

    // 카드 프리팹에 공통 카드 정보와 플레이어의 현재 보유 레벨을 표시한다.
    public void Bind(LobbyCardDefinition definition, int level)
    {
        LobbyCardInfo info = definition.Info;

        _icon.sprite = info.Icon;
        _nameText.text = info.DisplayName;
        _levelText.text = $"Lv. {level}\n+{info.BonusPerLevel * level:0.##%}";

        // 드롭을 받는 슬롯은 이 ID로 어떤 카드인지 확인한다.
        _dragItem.Bind(info.Id);
    }
}
