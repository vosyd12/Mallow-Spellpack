using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 선택이 잠긴 동안에도 누른 버튼의 시각 반응은 허용한다.
[RequireComponent(typeof(Button))]
public sealed class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Animator _face; // 로비 버튼의 기존 Bounce 애니메이터
    [SerializeField] private AnimationClip _bounce; // 정지한 전투에서도 직접 재생할 카드 크기 곡선
    private Button _button; // 상위 CanvasGroup을 포함한 실제 조작 가능 여부
    private readonly HashSet<int> _blocked = new(); // 잠금 중 누른 손가락을 뗄 때까지 추적한다.
    private Coroutine _playing; // 연속 입력 시 재시작할 카드 반동
    private Vector3 _rest; // 반동이 끝나거나 카드가 이동하기 전 복구할 배율

    // 같은 오브젝트의 버튼을 한 번만 찾는다.
    private void Awake() => _button = GetComponent<Button>();

    // eventData의 누름 시점에 잠금을 판정해 손을 늦게 떼도 선택되지 않게 한다.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        // 로비의 정상 클릭은 이미 OnClick에서 Bounce를 호출하므로 잠긴 경우만 보완한다.
        if (!_button.IsInteractable())
        {
            _blocked.Add(eventData.pointerId);
            eventData.eligibleForClick = false;
            if (_face != null)
            {
                _face.SetTrigger("Bounce");
            }
        }

        // 카드는 선택 가능 여부와 관계없이 독립적으로 눌림과 반동을 재생한다.
        if (_bounce != null)
        {
            StopBounce();
            _rest = transform.localScale;
            _playing = StartCoroutine(Bounce());
        }
    }

    // eventData의 포인터가 잠금 중 시작했다면 뒤따르는 클릭을 취소한다.
    public void OnPointerUp(PointerEventData eventData)
    {
        if (_blocked.Remove(eventData.pointerId))
        {
            eventData.eligibleForClick = false;
        }
    }

    // 전투 시간 배율과 무관하게 원본 클립의 늘어남과 수축을 순서대로 적용한다.
    private IEnumerator Bounce()
    {
        // elapsed는 누름 이후의 실제 경과 시간(초)이다.
        for (float elapsed = 0f; elapsed < _bounce.length; elapsed += Time.unscaledDeltaTime)
        {
            _bounce.SampleAnimation(gameObject, elapsed);
            yield return null;
        }

        transform.localScale = _rest;
        _playing = null;
    }

    // 뒤집기와 반동이 동시에 같은 크기를 덮어쓰지 않도록 제어권을 넘긴다.
    public void StopBounce()
    {
        if (_playing == null)
        {
            return;
        }

        StopCoroutine(_playing);
        _playing = null;
        transform.localScale = _rest;
    }

    // 창을 닫으면 남은 터치와 반동을 다음 열림에 넘기지 않는다.
    private void OnDisable()
    {
        StopBounce();
        _blocked.Clear();
    }
}
