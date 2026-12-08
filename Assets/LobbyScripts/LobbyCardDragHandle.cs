using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 카드 ID 전달과 별개로, 드래그 입력과 화면을 따라가는 미리보기를 처리한다.
[RequireComponent(typeof(LobbtyCardDragItem))]
public class LobbyCardDragHandle : MonoBehaviour, IInitializePotentialDragHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private Image _icon;

    private ScrollRect _scroll;
    private Image _preview;

    public bool IsCardDrag => _preview != null;

    // 세로 움직임이면 목록을 스크롤할 수 있도록 ScrollRect 입력을 준비한다.
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        _scroll = GetComponentInParent<ScrollRect>();
        if (_scroll != null)
        {
            _scroll.OnInitializePotentialDrag(eventData);
        }
    }

    // 목록에서는 가로 방향으로 카드를 집고, 장착 칸에서는 어느 방향으로든 집는다.
    public void OnBeginDrag(PointerEventData eventData)
    {
        Vector2 motion = eventData.position - eventData.pressPosition;
        if (_scroll != null && Mathf.Abs(motion.y) > Mathf.Abs(motion.x))
        {
            _scroll.OnBeginDrag(eventData);
            return;
        }

        _scroll = null;
        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
        GameObject preview = new GameObject("Card Drag Preview", typeof(RectTransform), typeof(Image));
        preview.transform.SetParent(canvas.transform, false);
        _preview = preview.GetComponent<Image>();
        _preview.raycastTarget = false;
        _preview.sprite = _icon.sprite;
        _preview.preserveAspect = true;
        _preview.rectTransform.sizeDelta = new Vector2(72f, 72f);
        OnDrag(eventData);
    }

    // 카드 미리보기는 포인터를 따라가고 원래 카드는 유효한 드롭까지 제자리에 둔다.
    public void OnDrag(PointerEventData eventData)
    {
        if (_scroll != null)
        {
            _scroll.OnDrag(eventData);
        }
        else if (_preview != null)
        {
            var layer = (RectTransform)_preview.transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                layer, eventData.position, eventData.pressEventCamera, out Vector2 position);
            _preview.rectTransform.anchoredPosition = position;
        }
    }

    // 장착 여부는 드롭 대상이 결정한다. 여기서는 드래그 UI만 정리한다.
    public void OnEndDrag(PointerEventData eventData)
    {
        if (_scroll != null)
        {
            _scroll.OnEndDrag(eventData);
        }

        ClearPreview();
    }

    // 창이 닫히거나 슬롯이 비활성화되면 미리보기가 화면에 남지 않게 한다.
    private void OnDisable() => ClearPreview();

    private void ClearPreview()
    {
        if (_preview != null)
        {
            Destroy(_preview.gameObject);
            _preview = null;
        }

        _scroll = null;
    }
}
