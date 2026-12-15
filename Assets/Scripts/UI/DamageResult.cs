// 개별 타격의 최종 피해량과 치명타 및 속성 상성 판정 결과를 보관한다.
public readonly struct DamageResult
{
    public int Damage { get; }
    public bool IsCritical { get; }
    public AffinityType Affinity { get; }

    // 계산이 완료된 피해량과 타격 판정 결과를 저장한다.
    public DamageResult(
        int damage,
        bool isCritical,
        AffinityType affinity)
    {
        Damage = damage;
        IsCritical = isCritical;
        Affinity = affinity;
    }
}