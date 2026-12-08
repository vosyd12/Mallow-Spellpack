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
    }

    [SerializeField] private LobbyProgression _progression;
    [SerializeField] private TMP_Text _pointsText;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private Button _saveButton;
    [SerializeField] private Button _undoButton;
    [SerializeField] private StatRow[] _rows;

    // 창이 열릴 때 현재 잔액과 미리보기 수치를 표시한다.
    private void OnEnable()
    {
        _progression.Changed += Refresh;
        Refresh();
    }

    // 비활성화된 창의 갱신 구독을 해제한다.
    private void OnDisable() => _progression.Changed -= Refresh;

    // 플러스 버튼은 Inspector의 행 번호에 해당하는 임시 강화량을 늘린다.
    public void UpgradeRow(int row) => _progression.ChangeDraft(_rows[row].Stat, 1);

    // 마이너스 버튼은 저장 전 강화량만 내린다.
    public void LowerRow(int row) => _progression.ChangeDraft(_rows[row].Stat, -1);

    // 창 하단의 저장 버튼에서 직접 강화를 확정한다.
    public void Save() => _progression.SaveUpgrades();

    // 창 하단의 되돌리기 버튼에서 임시 강화를 초기화한다.
    public void Undo() => _progression.UndoUpgrades();

    // 임시 강화로 바뀐 수치, 실제 잔액, 저장 시 필요한 비용을 함께 갱신한다.
    private void Refresh()
    {
        PlayerState stats = _progression.PreviewStats;
        int cost = _progression.StatUpgradeCost;
        _pointsText.text = $"{_progression.PointBalance} points available";
        _costText.text = $"{cost} points per upgrade\nTotal cost: {_progression.PendingCost}";
        _saveButton.interactable = _progression.PendingCost > 0 && _progression.PointBalance >= _progression.PendingCost;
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
}
