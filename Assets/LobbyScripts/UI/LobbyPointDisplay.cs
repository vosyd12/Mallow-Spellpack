using TMPro;
using UnityEngine;

public class LobbyPointDisplay : MonoBehaviour
{
    [SerializeField] 
    private LobbyProgression _progression;

    [SerializeField] 
    private TMP_Text _pointsText;

    // 로비에 들어오면 현재 잔액을 표시하고 이후 변경을 구독한다.
    private void OnEnable()
    {
        if (_progression == null || 
            _pointsText == null)
        {
            return;
        }

        _progression.Changed += Refresh;
        Refresh();
    }

    // 표시가 비활성화되면 잔액 변경 구독을 해제한다.
    private void OnDisable()
    {
        if (_progression != null)
        {
            _progression.Changed -= Refresh;
        }
    }

    // 저장된 영구 강화 포인트 잔액을 표시한다.
    private void Refresh()
    {
        _pointsText.text = $"POINTS {_progression.PointBalance}";
    }
}