using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 카드 ID 전달과 별개로, 드래그 입력과 화면을 따라가는 미리보기를 처리한다.
[RequireComponent(typeof(LobbtyCardDragItem))]
public class LobbyCardDragHandle : MonoBehaviour, IInitializePotentialDragHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [SerializeField] 
    private Image _icon;

    [SerializeField]
    private Vector2 _previewOffset = new Vector2(0f, 24f);
    private RectTransform _preview;

    private ScrollRect _scroll;

    private Vector3 _dragOrigin;
    private Coroutine _previewMotion;


    // 창이 닫히거나 원본 카드가 비활성화되면 미리보기를 정리한다.
    private void OnDisable() => ClearPreview();

    public bool IsCardDrag =>
        _preview != null && _previewMotion == null;

    // 장착이나 이동이 확정되면 미리보기를 즉시 정리한다.
    public void CompleteDrop() => ClearPreview();

    // eventData가 드래그로 소비되지 않은 탭이면 목록에서는 장착하고 슬롯에서는 해제한다.
    public void OnPointerClick(PointerEventData eventData)
    {
        // 드래그가 끝난 위치에서 추가 장착이나 해제가 일어나지 않게 한다.
        if (eventData.button != PointerEventData.InputButton.Left || eventData.dragging)
        {
            return;
        }

        string cardId = GetComponent<LobbtyCardDragItem>().CardId; // 현재 표시 중인 카드 ID
        if (TryGetComponent<LobbyCardSlot>(out var slot)) // 장착된 카드를 누른 칸
        {
            slot.Unequip(cardId);
            return;
        }

        // 보유 목록에 속한 카드만 빈칸을 자동으로 선택한다.
        GetComponentInParent<LobbyCardCollectionPanel>()?.EquipFirstEmpty(cardId);
    }

    // 세로 움직임이면 목록을 스크롤할 수 있도록 ScrollRect 입력을 준비한다.
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        ClearPreview();

        _scroll = GetComponentInParent<ScrollRect>();

        if (_scroll != null)
        {
            _scroll.OnInitializePotentialDrag(eventData);
        }
    }

    // eventData의 최초 이동 방향으로 스크롤과 장착 드래그 중 하나만 시작한다.
    public void OnBeginDrag(PointerEventData eventData)
    {
        eventData.eligibleForClick = false;
        Vector2 motion = eventData.position - eventData.pressPosition; // 누른 지점부터 이동한 화면 거리

        // 목록 전체가 보이면 아래로 곧장 끌어도 슬롯에 놓을 수 있다.
        if (_scroll != null && _scroll.vertical && _scroll.content != null &&
            _scroll.viewport != null && _scroll.content.rect.height > _scroll.viewport.rect.height &&
            Mathf.Abs(motion.y) > Mathf.Abs(motion.x))
        {
            _scroll.OnBeginDrag(eventData);
            return;
        }

        _scroll = null;

        // 표시할 아이콘이 없는 슬롯에서는 드래그 미리보기를 만들지 않는다.
        if (_icon == null || 
            _icon.sprite == null)
        {
            return;
        }

        // 잘못 놓았을 때 미리보기가 돌아갈 원본 아이콘의 중심을 기록한다.
        RectTransform iconRect = _icon.rectTransform;
        _dragOrigin = iconRect.TransformPoint(iconRect.rect.center);

        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;

        GameObject preview = new GameObject(
            "Card Drag Preview", typeof(RectTransform), typeof(Image));

        preview.transform.SetParent(canvas.transform, false);

        // 아이콘 미리보기가 입력을 가로채지 않아야 슬롯이 드롭을 받는다.
        Image previewIcon = preview.GetComponent<Image>();
        previewIcon.sprite = _icon.sprite;
        previewIcon.preserveAspect = true;
        previewIcon.raycastTarget = false;

        _preview = previewIcon.rectTransform;
        _preview.anchorMin = 
            _preview.anchorMax = new Vector2(0.5f, 0.5f);

        _preview.pivot = new Vector2(0.5f, 0.5f);
        _preview.sizeDelta = new Vector2(72f, 72f);
        _preview.localScale = Vector3.one * 0.82f;

        _preview.SetAsLastSibling();

        OnDrag(eventData);

        StartCoroutine(PlayPickup(_preview));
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
            RectTransform layer = (RectTransform)_preview.parent;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                layer, eventData.position, 
                eventData.pressEventCamera, 
                out Vector2 position))
            {
                _preview.localPosition = (Vector3)(position + _previewOffset);
            }
        }
    }

    // 드롭이 처리되지 않은 카드만 출발 위치로 되돌린다.
    public void OnEndDrag(PointerEventData eventData)
    {
        // 목록을 스크롤했다면 움직임을 끝내고 드래그 상태를 정리한다.
        if (_scroll != null)
        {
            _scroll.OnEndDrag(eventData);
            ClearPreview();
            return;
        }

        // 유효한 드롭은 대상이 미리보기를 정리하므로 여기서는 복귀시키지 않는다.
        if (!IsCardDrag)
        {
            return;
        }

        _previewMotion = StartCoroutine(MovePreview(_dragOrigin, 0.10f));
    }

    // 미리보기가 목표 위치에 도착하면 화면에서 정리한다.
    private IEnumerator MovePreview(Vector3 destination, float duration)
    {
        RectTransform rect = _preview;
        Vector3 start = rect.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            yield return null;

            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            rect.position = Vector3.Lerp(start, destination, eased);
        }

        _previewMotion = null;
        ClearPreview();
    }

    // 진행 중인 이동과 미리보기를 정리하고 다음 드래그를 준비한다.
    private void ClearPreview()
    {
        if (_previewMotion != null)
        {
            StopCoroutine(_previewMotion);
            _previewMotion = null;
        }

        if (_preview != null)
        {
            Destroy(_preview.gameObject);
            _preview = null;
        }

        _scroll = null;
    }

    // 카드를 집는 순간 잠깐 커졌다가 드래그 크기로 돌아오게 한다.
    private IEnumerator PlayPickup(RectTransform preview)
    {
        const float duration = 0.06f;
        const float baseScale = 0.82f;
        const float peakScale = 0.94f;
        float elapsed = 0f;

        // 빠르게 드롭해 미리보기가 정리되면 집기 효과도 끝낸다.
        while (preview != null && 
            _preview == preview && 
            elapsed < duration)
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(baseScale, peakScale, Mathf.Sin(progress * Mathf.PI));
            preview.localScale = Vector3.one * scale;

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        // 같은 카드가 여전히 드래그 중이면 기준 크기로 마무리한다.
        if (preview != null && 
            _preview == preview)
        {
            preview.localScale = Vector3.one * baseScale;
        }
    }
}
