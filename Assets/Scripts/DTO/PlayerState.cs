// 한 플레이어의 현재 성장·자원·전투 수치를 보관한다.
public struct PlayerState
{
    public string Name;
    public int Level;
    public int Exp;
    public int Gold;

    public int HP;

    public int MP;

    public int STR;    // 힘 - 물리공격에 영향

    public int DEX;    // 민첩 - 이동속도, 공격속도 영향

    public int CON;    // 건강 - HP, 물리방어에 영향

    public int INT;    // 지능 - 마법공격에 영향

    public int WIS;    // 지혜 - MP, 마법방어에 영향

    public int LUK;    // 운 - 치명타확률, 치명타 데미지 영향

    public int AFF;    // 애정 - 펫 수용량에 영향

    public PlayerStat Stats;
}

public enum EPlayerJob
{
    ESward,
    EArcher,
    EWizard
}

// 스탯창의 각 강화 버튼이 전달하는 대상
public enum PlayerStat
{
    MaxHP,
    MaxMP,
    STR,
    DEX,
    CON,
    INT,
    WIS,
    LUK,
    AFF
}