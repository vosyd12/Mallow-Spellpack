using TMPro;
using UnityEngine;

public class LobbyPointDisplay : MonoBehaviour
{
    [SerializeField] 
    private LobbyProgression _progression;

    [SerializeField] 
    private TMP_Text _pointsText;

    [SerializeField]
    private TMP_Text _spentText;

    [SerializeField]
    private Animation _spentFeedback;

#if UNITY_EDITOR
    [SerializeField, Min(0)] private int _pointCount;
    private int _displayedPointCount;

    // Inspector에서 값을 바꾼 프레임에만 실제 잔액에 적용한다.
    private void Update()
    {
        if (_progression == null || _pointsText == null ||
            _pointCount == _displayedPointCount)
        {
            return;
        }

        _progression.SetTestPointBalance(_pointCount);
    }
#endif

    // 로비에 들어오면 현재 잔액을 표시하고 이후 변경을 구독한다.
    private void OnEnable()
    {
        if (_progression == null || 
            _pointsText == null)
        {
            return;
        }

        _progression.Changed += Refresh;
        _progression.PointsSpent += PlaySpentFeedback;
        Refresh();
    }

    // 표시가 비활성화되면 잔액 변경 구독을 해제한다.
    private void OnDisable()
    {
        if (_progression != null)
        {
            _progression.Changed -= Refresh;
            _progression.PointsSpent -= PlaySpentFeedback;
        }
    }

    // 현재 잔액을 우측 상단과 Inspector에 표시한다.
    private void Refresh()
    {
        int balance = _progression.PointBalance;
        _pointsText.text = balance.ToString();

#if UNITY_EDITOR
        _pointCount = balance;
        _displayedPointCount = balance;
#endif
    }

    // 실제 차감액을 표시하고 차감 효과를 처음부터 재생한다.
    private void PlaySpentFeedback(int amount)
    {
        if (_spentText == null || 
            _spentFeedback == null ||
            _spentFeedback.clip == null)
        {
            return;
        }

        _spentText.text = $"−{amount}";
        _spentFeedback.Stop();
        _spentFeedback.Play();
    }
}
