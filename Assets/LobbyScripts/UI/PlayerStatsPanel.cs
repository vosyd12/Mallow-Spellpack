using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatsPanel : MonoBehaviour
{
    [Serializable]
    private class StatRow
    {
        public PlayerStat Stat;
        public TMP_Text ValueText;
        public Button UpgradeButton;
        public Button LowerButton;
        public TMP_Text ChangeText;
        public Animation Feedback;
    }

    [SerializeField] 
    private LobbyProgression _progression;

    [SerializeField] 
    private TMP_Text _pointsText;

    [SerializeField] 
    private TMP_Text _costText;

    [SerializeField] 
    private Button _saveButton;

    [SerializeField] 
    private Button _undoButton;

    [SerializeField] 
    private StatRow[] _rows;

    [SerializeField]
    private TMP_Text _saveButtonText;

    [SerializeField]
    private Animation _savedFeedback;

    // 플러스 버튼이 지정된 행의 임시 강화량을 늘린다.
    public void UpgradeRow(int row) => ChangeRow(row, 1);

    // 마이너스 버튼이 지정된 행의 임시 강화량을 줄인다.
    public void LowerRow(int row) => ChangeRow(row, -1);

    // 창이 열릴 때 현재 잔액과 미리보기 수치를 표시한다.
    private void OnEnable()
    {
        _progression.Changed += Refresh;
        Refresh();
    }

    // 비활성화된 창의 갱신 구독을 해제한다.
    private void OnDisable() => _progression.Changed -= Refresh;

    // 창 하단의 되돌리기 버튼에서 임시 강화를 초기화한다.
    public void Undo() => _progression.UndoUpgrades();

    // 임시 강화로 바뀐 수치, 실제 잔액, 저장 시 필요한 비용을 함께 갱신한다.
    private void Refresh()
    {
        int pendingCost = _progression.PendingCost;

        if (_saveButtonText != null)
        {
            _saveButtonText.text = pendingCost > 0 ? $"SAVE · {pendingCost} POINTS" : "SAVE";
        }

        if (pendingCost == 0)
        {
            ClearChangePreviews();
        }

        PlayerState stats = _progression.PreviewStats;
        int cost = _progression.StatUpgradeCost;

        _pointsText.text = $"{_progression.PointBalance} points available";

        _costText.text = 
            $"{cost} points per upgrade\nTotal cost: {_progression.PendingCost}";

        _saveButton.interactable = 
            _progression.PendingCost > 0 && 
            _progression.PointBalance >= _progression.PendingCost;

        _undoButton.interactable = _progression.PendingCost > 0;

        foreach (StatRow row in _rows)
        {
            row.ValueText.text = GetValueText(row.Stat, stats);
            row.UpgradeButton.interactable = _progression.AvailablePoints >= cost;
            row.LowerButton.interactable = _progression.CanLowerStat(row.Stat);
        }
    }

    // 스탯별 단위가 드러나도록 수치를 표시한다.
    private static string GetValueText(PlayerStat stat, PlayerState stats)
    {
        return stat switch
        {
            PlayerStat.MaxHP => stats.MaxHP.ToString(),
            PlayerStat.MoveSpeed => $"{stats.MoveSpeed:0.##}",
            PlayerStat.SkillDamage => $"{stats.SkillDamageBonus:+0.##%;-0.##%;0%}",
            PlayerStat.CriticalChance => $"{stats.CriticalChance:0.##%}",
            PlayerStat.CriticalDamage => $"{stats.CriticalMultiplier:0.##%}",
            _ => "-"
        };
    }

    // 임시 강화 전후의 수치가 달라지면 변경 내용을 표시하고 행 효과를 재생한다.
    private void ChangeRow(int rowIndex, int direction)
    {
        StatRow row = _rows[rowIndex];
        PlayerState before = _progression.PreviewStats;

        _progression.ChangeDraft(row.Stat, direction);

        PlayerState after = _progression.PreviewStats;
        string beforeText = GetValueText(row.Stat, before);
        string afterText = GetValueText(row.Stat, after);

        if (beforeText == afterText)
        {
            return;
        }

        ClearChangePreviews();

        if (row.ChangeText != null)
        {
            string delta = GetDeltaText(row.Stat, before, after);
            row.ChangeText.text = $"{beforeText} → {afterText} ({delta})";
        }

        if (row.Feedback != null)
        {
            row.Feedback.Stop();
            row.Feedback.Play(direction > 0 ? "Upgrade" : "Lower");
        }
    }

    // 마지막으로 조정한 행만 전후 수치를 표시하도록 이전 문구를 지운다.
    private void ClearChangePreviews()
    {
        foreach (StatRow row in _rows)
        {
            if (row.ChangeText != null)
            {
                row.ChangeText.text = string.Empty;
            }
        }
    }

    // 일반 수치는 증감량으로, 백분율 수치는 퍼센트포인트 차이로 표시한다.
    private static string GetDeltaText(PlayerStat stat, PlayerState before, PlayerState after)
    {
        const string signedNumber = "+0.##;-0.##;0";

        return stat switch
        {
            PlayerStat.MaxHP => 
            (after.MaxHP - before.MaxHP).ToString(signedNumber),

            PlayerStat.MoveSpeed => 
            (after.MoveSpeed - before.MoveSpeed).ToString(signedNumber),

            PlayerStat.SkillDamage => 
            $"{(after.SkillDamageBonus - before.SkillDamageBonus) * 100f:+0.##;-0.##;0}%p",

            PlayerStat.CriticalChance => 
            $"{(after.CriticalChance - before.CriticalChance) * 100f:+0.##;-0.##;0}%p",

            PlayerStat.CriticalDamage => 
            $"{(after.CriticalMultiplier - before.CriticalMultiplier) * 100f:+0.##;-0.##;0}%p",
            _ => "-"
        };
    }

    // 저장 버튼으로 임시 강화를 확정하고 성공한 경우에만 피드백을 재생한다.
    public void Save()
    {
        if (_progression.PendingCost <= 0 || !_progression.SaveUpgrades())
        {
            return;
        }

        if (_savedFeedback != null)
        {
            _savedFeedback.Stop();
            _savedFeedback.Play();
        }
    }
}
