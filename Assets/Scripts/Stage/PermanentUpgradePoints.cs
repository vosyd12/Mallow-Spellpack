using UnityEngine;

public static class PermanentUpgradePoints
{
    private const string BalanceKey = 
        "PermanentUpgradePoints.Balance";

    public static int Balance => 
        PlayerPrefs.GetInt(BalanceKey, 0);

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

    public static bool TrySpend(int amount)
    {
        int balance = Balance;

        if (amount <= 0 || balance < amount)
        {
            return false;
        }

        // 호출부에서 구매 결과를 기록한 뒤 잔액과 함께 저장한다.
        PlayerPrefs.SetInt(BalanceKey, balance - amount);
        return true;
    }

    public static void SetTestBalance(int amount)
    {
        PlayerPrefs.SetInt(BalanceKey, Mathf.Max(0, amount));

        PlayerPrefs.Save();
    }
}