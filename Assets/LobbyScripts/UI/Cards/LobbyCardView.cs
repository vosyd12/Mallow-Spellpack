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


    // 현재 카드의 아이콘과 표시 문구를 미리보기로 복사한다.
    public void CopyAppearanceTo(LobbyCardView preview)
    {
        // 미리보기 참조가 없으면 화면에 표시된 원본 카드를 그대로 유지한다.
        if (preview == null)
        {
            return;
        }

        // 카드 ID와 장착 상태는 건드리지 않고 화면에 보이는 정보만 전달한다.
        preview._icon.sprite = _icon.sprite;
        preview._nameText.text = _nameText.text;
        preview._levelText.text = _levelText.text;
    }
}
