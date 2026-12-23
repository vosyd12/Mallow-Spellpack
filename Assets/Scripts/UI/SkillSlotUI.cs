using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 획득 순서에 해당하는 스킬의 아이콘, 레벨과 남은 쿨다운을 슬롯에 표시한다.
public class SkillSlotUI : MonoBehaviour
{
    [SerializeField] 
    private PlayerSkill _playerSkill;

    [SerializeField, Min(0)]
    private int _slotIndex;

    [SerializeField] 
    private Image _icon;
    [SerializeField]
    private Image _cooldownOverlay;
    [SerializeField] 
    private TMP_Text _cooldownText;
    [SerializeField]
    private TMP_Text _levelText;
    [SerializeField]
    private Color _maxLevelColor = new Color32(255, 215, 64, 255);

    private bool _receiving; // 카드 아이콘이 도착할 때까지 기존 아이콘과 레벨 표시를 유지한다.
    public RectTransform IconTarget => _icon.rectTransform; // 카드에서 날아오는 그림의 최종 위치와 크기

    // skill이 이 슬롯에 실제 배정됐는지 확인한다.
    public bool Shows(SkillBehaviour skill) => _playerSkill.GetLearnedSkill(_slotIndex) == skill;

    // receiving이 false가 되면 도착하거나 중단된 프레임에 확정된 레벨을 바로 표시한다.
    public void SetReceiving(bool receiving)
    {
        _receiving = receiving;
        if (!receiving)
        {
            RefreshState();
        }
    }

    private Color _levelColor;
    private int _lastSeconds = -1;
    private int _lastLevel = -1;


    // 최대 레벨 색으로 바뀌기 전에 LevelText의 기본 글자색을 보관한다.
    private void Awake()
    {
        if (_levelText != null)
        {
            _levelColor = _levelText.color;
        }
    }

    private void OnEnable()
    {
        _lastLevel = -1;
        RefreshState();
    }

    // 이동 중인 아이콘이 슬롯에 먼저 나타나지 않도록 갱신을 잠시 미룬다.
    private void Update()
    {
        if (!_receiving)
        {
            RefreshState();
        }
    }

    private void RefreshState()
    {
        SkillBehaviour skill = _playerSkill != null ?
            _playerSkill.GetLearnedSkill(_slotIndex) : null;

        // 빈 슬롯에는 레벨을 표시하지 않고, 쿨다운 중에도 획득한 스킬의 레벨은 유지한다.
        SkillData data = skill != null ? skill.Data : null;
        RefreshLevel(data);
        Sprite icon = data != null ? data._iconSprite : null;

        float remaining = skill != null ? skill.CooldownRemaining : 0f;
        float duration = skill != null ? skill.CooldownDuration : 0f;
        bool isCoolingDown = remaining > 0f && duration > 0f;

        if (_icon != null)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
        }

        if (_cooldownOverlay != null)
        {
            _cooldownOverlay.enabled = isCoolingDown;
            _cooldownOverlay.fillAmount = isCoolingDown
                ? Mathf.Clamp01(remaining / duration)
                : 0f;

            _cooldownOverlay.gameObject.SetActive(isCoolingDown);
        }

        if (_cooldownText != null)
        {
            _cooldownText.enabled = isCoolingDown;
            _cooldownText.gameObject.SetActive(isCoolingDown);

            int seconds = Mathf.CeilToInt(remaining);

            if (isCoolingDown && seconds != _lastSeconds)
            {
                _lastSeconds = seconds;
                _cooldownText.text = seconds.ToString();
            }
        }
    }

    // 획득, 강화 또는 슬롯 초기화로 레벨이 바뀔 때만 문구와 색을 갱신한다.
    private void RefreshLevel(SkillData data)
    {
        int level = data != null ? data._level : 0;

        if (_levelText == null || 
            level == _lastLevel)
        {
            return;
        }

        _lastLevel = level;
        _levelText.gameObject.SetActive(level > 0);

        if (level > 0)
        {
            _levelText.SetText("Lv{0}", level);
            _levelText.color = 
                data.CanLevelUp ? _levelColor : _maxLevelColor;
        }
    }
}
