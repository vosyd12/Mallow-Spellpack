using UnityEngine;

public static class PermanentUpgradePoints
{
    private const string BalanceKey = "PermanentUpgradePoints.Balance";

    public static int Balance => PlayerPrefs.GetInt(BalanceKey, 0);

    public static void Add(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int updatedBalance = Balance + amount;
        PlayerPrefs.SetInt(BalanceKey, updatedBalance);

        // 정산 시점에 저장해 앱을 다시 열어도 포인트를 유지한다.
        PlayerPrefs.Save();
    }
}