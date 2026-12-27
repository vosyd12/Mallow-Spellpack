using UnityEngine;

// 마력의 위성 자동 시전
public class ArcaneOrbitSkill : SkillBehaviour
{
    [SerializeField] private ArcaneOrbit _orbitPrefab;
    private readonly System.Collections.Generic.List<ArcaneOrbit> _satellites = new();

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "ArcaneOrbit",
        _element = Element.Pure,
        _shape = SkillData.SkillShape.Orbit,
        _baseDamage = 8f,
        _coolDown = 6f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "마력 위성이 주위를 돌며 적을 공격합니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"위성 {level}개";

    // 플레이어 주변에 레벨당 한 개의 위성을 배치한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _orbitPrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Data.LevelCappedAtFive; // 이번 시전의 1~5단계 효과 레벨
        // 강한 쿨다운 감소가 있어도 두 세대의 위성이 중첩되지 않게 한다.
        _satellites.RemoveAll(orbit => orbit == null);
        if (_satellites.Count > 0)
        {
            return false;
        }

        var cast = new SkillCast(player, enemySpawner, Data);
        for (int i = 0; i < level; i++)
        {
            var orbit = Instantiate(_orbitPrefab, player.transform.position, Quaternion.identity);
            orbit.Launch(cast, 2f * Mathf.PI * i / level);
            _satellites.Add(orbit);
        }

        return true;
    }
}
