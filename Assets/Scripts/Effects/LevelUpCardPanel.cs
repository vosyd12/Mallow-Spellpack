using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 레벨업 카드를 표시하고 등장·선택·확정 연출 동안 전투 시간을 관리한다.
public class LevelUpCardPanel : MonoBehaviour
{
    private enum PanelState
    {
        Closed,
        Opening,
        Choosing,
        Flipping,
        Confirming
    }

    private static readonly int OpenTrigger = Animator.StringToHash("Open");
    private static readonly int ConfirmTrigger = Animator.StringToHash("Confirm");
    private static readonly int SelectedCard = Animator.StringToHash("SelectedCard");

    [SerializeField] 
    private Player _player;

    [SerializeField] 
    private GameObject _cardRoot;

    [SerializeField] 
    private Button[] _cardButtons;

    [SerializeField]
    private PlayerSkill _playerSkill;

    [SerializeField]
    private TMP_Text[] _cardLabels = new TMP_Text[3];

    [SerializeField]
    private Image[] _cardIcons = new Image[3];
    [SerializeField] private Sprite _pointIcon; // 스킬 후보가 부족한 칸에 표시할 전투 점수 그림
    private const int ScoreReward = 100; // 카드 한 장을 확정할 때 이번 판에 더하는 고정 점수
    private readonly List<SkillBehaviour> _cardChoices = new(); // 앞쪽 칸에 배정한 실제 스킬만 보관한다.

    [SerializeField] private Button _preview; // 위쪽에 펼쳐지는 뒷면과 두 번째 선택 버튼
    [SerializeField] private Image _previewIcon; // 뒷면 스킬 그림과 이동 시작점
    [SerializeField] private TMP_Text _previewTitle; // 선택한 스킬 이름
    [SerializeField] private TMP_Text _comparison; // 스킬 설명과 현재·다음 레벨 수치
    [SerializeField] private TMP_Text _hint; // 획득 또는 강화 확정 안내
    [SerializeField] private Image _flight; // 카드 밖에서 슬롯까지 이동하는 아이콘
    [SerializeField] private RectTransform _header; // 뒷면과 겹칠 때 숨기는 제목
    [SerializeField] private SkillSlotUI[] _slots; // 획득 또는 강화한 스킬의 도착점을 찾을 HUD 슬롯
    [SerializeField, Min(0.1f)] private float _flipDuration = 0.23f; // 뒤집기 시간(초)
    [SerializeField, Min(0.1f)] private float _flightDuration = 0.44f; // 아이콘 이동 시간(초)

    private int _selected = -1; // 미리보는 후보 번호, -1이면 아직 선택하지 않은 상태
    private Vector2 _home; // 선택한 앞면이 원래 위치로 돌아갈 좌표
    private bool _clipDone; // 기존 확정 클립의 종료 이벤트 수신 여부
    private SkillSlotUI _destination; // 이동 중 표시 갱신을 보류한 슬롯
    private bool _arrived; // 아이콘이 HUD에 도착했는지 여부

    private Animator _animator;
    private PanelState _state;
    private float _timeScaleBeforeCard;

    // 뒷면은 현재 후보 번호가 매번 달라지므로 클릭 시점에 번호를 읽는다.
    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _preview.onClick.AddListener(ConfirmPreview);
        _cardRoot.SetActive(false);
    }

    private void OnEnable()
    {
        _player.LeveledUp += Open;
    }

    private void OnDisable()
    {
        _player.LeveledUp -= Open;

        if (_state != PanelState.Closed)
        {
            Close();
        }
    }

    private void Open()
    {
        if (_state != PanelState.Closed ||
            _playerSkill == null ||
            !PrepareCards())
        {
            return;
        }


        // 현재 시간 배율을 저장하고 카드 선택 중 전투를 멈춘다.
        _timeScaleBeforeCard = Time.timeScale;
        _state = PanelState.Opening;
        _player.SetLevelUpCardOpen(true);
        Time.timeScale = 0f;

        SetCardButtonsInteractable(false);
        _cardRoot.SetActive(true);
        _animator.SetTrigger(OpenTrigger);
    }

    // 등장 클립의 마지막 Animation Event
    public void FinishOpening()
    {
        if (_state != PanelState.Opening)
        {
            return;
        }

        _state = PanelState.Choosing;
        SetCardButtonsInteractable(true);
    }

    // cardIndex는 아래쪽 후보 번호다. 같은 후보의 두 번째 선택만 스킬을 적용한다.
    public void ConfirmSelection(int cardIndex)
    {
        // 등장, 이동, 확정 중의 입력은 버튼 반동만 허용한다.
        if (_state != PanelState.Choosing || cardIndex < 0 || cardIndex >= _cardButtons.Length)
        {
            return;
        }

        // 다른 후보를 누르면 기존 앞면을 돌려놓고 새 후보를 뒤집는다.
        if (_selected != cardIndex)
        {
            RestoreFront();
            _selected = cardIndex;
            _state = PanelState.Flipping;
            SetCardButtonsInteractable(false);
            StartCoroutine(FlipCard());
            return;
        }

        // 스킬 후보 뒤에 남은 모든 칸은 점수 카드다. 실제 스킬만 습득 여부와 슬롯을 검사한다.
        bool isScoreCard = cardIndex >= _cardChoices.Count; // 선택한 칸의 보상 종류
        SkillBehaviour skill = isScoreCard ? null : _cardChoices[cardIndex]; // 스킬일 때만 슬롯으로 보낼 대상
        if (!isScoreCard && !_playerSkill.TryChooseSkill(skill))
        {
            return;
        }

        _state = PanelState.Confirming;
        _preview.interactable = false;
        _preview.image.raycastTarget = false;
        SetCardButtonsInteractable(false);
        _animator.SetInteger(SelectedCard, cardIndex);
        _animator.SetTrigger(ConfirmTrigger);

        // 확정 상태가 중복 입력을 막은 뒤 이번 판에 한 번만 더한다. 슬롯 이동 없이 확인 클립만 기다린다.
        if (isScoreCard)
        {
            _player.AddLevelUpScore(ScoreReward);
            _preview.gameObject.SetActive(false);
            _arrived = true;
            return;
        }

        // i는 검사할 HUD 슬롯 번호다. 각 슬롯이 자신의 배정 정보를 확인한다.
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] != null && _slots[i].Shows(skill))
            {
                _destination = _slots[i];
                _destination.SetReceiving(true);
                StartCoroutine(FlyToSlot(_destination.IconTarget));
                return;
            }
        }

        // HUD 참조가 유실돼도 확정한 전투가 멈추지 않게 한다.
        Debug.LogError("스킬 아이콘의 도착 슬롯을 확인해 주세요.", this);
        _arrived = true;
    }

    // 상단 뒷면을 다시 누르면 현재 미리보기 번호를 그대로 확정한다.
    private void ConfirmPreview() => ConfirmSelection(_selected);

    // 스킬을 실제로 올리지 않고 현재 수치와 적용 예정 수치를 비교한다.
    private void ShowDetails()
    {
        // 미리보기에서는 보상을 지급하지 않고 기존의 두 번째 선택으로만 확정한다.
        if (_selected >= _cardChoices.Count)
        {
            _previewTitle.text = "전투 점수";
            _previewIcon.sprite = _pointIcon;
            _previewIcon.enabled = _pointIcon != null;
            _comparison.text = $"이번 판의 최종 점수에 더해집니다.\n\n<color=#89FFD0>전투 점수 +{ScoreReward}점</color>";
            _hint.text = "다시 눌러 획득";
            return;
        }

        SkillBehaviour skill = _cardChoices[_selected]; // 현재 뒷면에 표시할 스킬
        int next = skill.IsLearned ? skill.Data._level + 1 : 1; // 확정 후 레벨
        string current = skill.IsLearned
            ? $"현재 Lv.{next - 1}   {skill.DescribeLevel(next - 1)}"
            : "새 스킬"; // 처음 얻는 스킬은 이전 수치가 없다.

        _previewTitle.text = $"<color=#FFE6A3>{skill.Data.DisplayName}</color>";
        _previewIcon.sprite = skill.Data._iconSprite;
        _previewIcon.enabled = true;
        _comparison.text = $"{skill.CardDescription}\n\n{current}\n" +
            $"<color=#89FFD0>적용 Lv.{next}   {skill.DescribeLevel(next)}</color>";
        _hint.text = skill.IsLearned ? "다시 눌러 강화" : "다시 눌러 획득";
    }

    // 전투 정지 중에도 앞면을 접고 같은 위치에서 뒷면을 펼쳐 상단에 안착시킨다.
    private IEnumerator FlipCard()
    {
        RectTransform front = (RectTransform)_cardButtons[_selected].transform; // 아래쪽 원본
        RectTransform back = (RectTransform)_preview.transform; // 상단 목적지 겸 상세 화면
        front.GetComponent<ButtonPressFeedback>().enabled = false;
        _home = front.anchoredPosition;
        Vector3 start = front.position; // 앞면 중심의 월드 좌표
        Vector3 end = back.position; // Inspector에서 정한 뒷면 중심
        _header.gameObject.SetActive(false);
        _preview.interactable = false;
        _preview.image.raycastTarget = false;
        ShowDetails();

        // elapsed는 실제 경과 초, t는 진행률이다. 절반에서 보이는 면을 교체한다.
        for (float elapsed = 0f; elapsed < _flipDuration; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / _flipDuration;
            Vector3 point = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t)); // 두 면이 공유하는 중심
            float width = Mathf.Abs(Mathf.Cos(Mathf.PI * t)); // 옆면에서 폭이 0이 되는 회전 투영
            if (t < 0.5f)
            {
                front.position = point;
                front.localScale = new Vector3(width, 1f + t * 0.7f, 1f);
            }
            else
            {
                front.gameObject.SetActive(false);
                back.gameObject.SetActive(true);
                back.position = point;
                back.localScale = new Vector3(width, 0.4f + t * 0.6f, 1f);
            }
            yield return null;
        }

        // 낮은 프레임에서도 최종 자세를 보장하고 짧게 두 번 튀며 안착한다.
        front.gameObject.SetActive(false);
        back.gameObject.SetActive(true);
        back.anchoredPosition = Vector2.zero;
        for (float elapsed = 0f; elapsed < 0.12f; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / 0.12f; // 안착 구간 진행률
            float pulse = Mathf.Sin(4f * Mathf.PI * t) * (1f - t) * 0.08f; // 점차 줄어드는 반동
            back.localScale = new Vector3(1f - pulse * 0.5f, 1f + pulse, 1f);
            yield return null;
        }

        back.localScale = Vector3.one;
        _state = PanelState.Choosing;
        SetCardButtonsInteractable(true);
        _preview.image.raycastTarget = true;
        _preview.interactable = true;
    }

    // target은 이번 스킬의 실제 HUD 아이콘이다. 카드가 접히며 그림만 곡선으로 이동한다.
    private IEnumerator FlyToSlot(RectTransform target)
    {
        RectTransform icon = _flight.rectTransform; // 카드와 독립적으로 이동할 그림
        Vector3 start = _previewIcon.rectTransform.position; // 상세 화면의 아이콘 중심
        _flight.sprite = _previewIcon.sprite;
        _flight.gameObject.SetActive(true);
        _previewIcon.enabled = false;

        // elapsed는 실제 경과 초다. 중간에 아이콘을 키운 뒤 도착할 슬롯 크기로 맞춘다.
        for (float elapsed = 0f; elapsed < _flightDuration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / _flightDuration); // 출발과 도착을 완화한 진행률
            float arc = 4f * t * (1f - t); // 경로 중간에서 가장 큰 곡선 높이
            icon.position = Vector3.Lerp(start, target.position, t)
                + (target.up + target.right * 0.7f) * (arc * target.rect.height * target.lossyScale.y);
            icon.sizeDelta = Vector2.Lerp(_previewIcon.rectTransform.rect.size, target.rect.size, t);
            icon.localScale = Vector3.one * (1f + 0.4f * arc);
            _preview.transform.localScale = Vector3.one * (1f - Mathf.SmoothStep(0f, 1f, elapsed / 0.14f));
            yield return null;
        }

        // 아래쪽 실제 슬롯이 아이콘을 이어받는다. 클립과 이동이 모두 끝나야 전투를 재개한다.
        icon.position = target.position;
        _destination.SetReceiving(false);
        _destination = null;
        _flight.gameObject.SetActive(false);
        _preview.gameObject.SetActive(false);
        _arrived = true;
        if (_clipDone)
        {
            Close();
        }
    }

    // 다른 카드를 비교하거나 패널을 닫을 때 이동한 후보의 원래 배치를 복원한다.
    private void RestoreFront()
    {
        if (_selected >= 0)
        {
            RectTransform front = (RectTransform)_cardButtons[_selected].transform; // 원래 위치로 복원할 후보
            front.anchoredPosition = _home;
            front.localScale = Vector3.one;
            front.GetComponent<ButtonPressFeedback>().enabled = true;
            front.gameObject.SetActive(true);
            _selected = -1;
        }

        _preview.gameObject.SetActive(false);
        ((RectTransform)_preview.transform).anchoredPosition = Vector2.zero;
        _preview.transform.localScale = Vector3.one;
        _flight.gameObject.SetActive(false);
        _header.gameObject.SetActive(true);
    }

    // 기존 확인 클립의 마지막 이벤트가 이동보다 빨라도 슬롯 도착을 기다린다.
    public void FinishConfirmation()
    {
        if (_state != PanelState.Confirming)
        {
            return;
        }

        _clipDone = true;
        if (_arrived)
        {
            Close();
        }
    }


    // 확정 완료 또는 비활성화 시 모든 이동과 입력 상태를 초기화한다.
    private void Close()
    {
        _state = PanelState.Closed;
        StopAllCoroutines();

        // 이동 도중 패널이 꺼져도 이미 획득한 스킬의 표시가 잠기지 않게 한다.
        if (_destination != null)
        {
            _destination.SetReceiving(false);
            _destination = null;
        }

        RestoreFront();
        _arrived = false;
        _clipDone = false;

        // 카드를 열기 전 배율로 복원하고 다음 레벨업을 허용한다.
        Time.timeScale = _timeScaleBeforeCard;
        _player.SetLevelUpCardOpen(false);

        _animator.ResetTrigger(OpenTrigger);
        _animator.ResetTrigger(ConfirmTrigger);
        _cardRoot.SetActive(false);
    }

    // interactable은 점수 카드를 포함한 전체 후보의 입력 허용 여부다.
    private void SetCardButtonsInteractable(bool interactable)
    {
        foreach (Button button in _cardButtons) // button은 현재 입력 상태를 적용할 후보 버튼이다.
        {
            button.interactable = interactable;
        }
    }

    // 스킬을 먼저 뽑고 나머지 칸을 점수 카드로 채운다. 표시할 버튼이 있으면 창을 연다.
    private bool PrepareCards()
    {
        _playerSkill.GetCardCandidates(_cardChoices);

        int count = Mathf.Min(_cardChoices.Count, _cardButtons.Length); // 이번에 표시할 실제 스킬 수

        // i번째부터 남은 후보 중 randomIndex를 뽑아 앞쪽에 중복 없이 배치한다.
        for (int i = 0; i < count; i++)
        {
            int randomIndex = Random.Range(i, _cardChoices.Count);
            (_cardChoices[i], _cardChoices[randomIndex]) =
                (_cardChoices[randomIndex], _cardChoices[i]);
        }
        _cardChoices.RemoveRange(count, _cardChoices.Count - count);

        // i는 앞면 번호다. 실제 스킬 수가 0이어도 모든 버튼을 사용할 수 있다.
        for (int i = 0; i < _cardButtons.Length; i++)
        {
            _cardButtons[i].gameObject.SetActive(true);
            SkillBehaviour skill = i < count ? _cardChoices[i] : null; // 남은 칸은 점수 카드
            Image icon = _cardIcons[i]; // 현재 카드의 앞면 아이콘
            icon.sprite = skill != null ? skill.Data._iconSprite : _pointIcon;
            icon.enabled = icon.sprite != null;

            if (skill == null)
            {
                _cardLabels[i].text = $"전투 점수\n+{ScoreReward}점";
                continue;
            }

            string action = skill.IsLearned // 현재 스킬의 획득 또는 강화 안내
                ? $"강화 · Lv. {skill.Data._level + 1}"
                : "획득 · Lv. 1";
            _cardLabels[i].text = $"{skill.Data.DisplayName}\n{action}";
        }

        return _cardButtons.Length > 0;
    }
}