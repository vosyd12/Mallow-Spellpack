using UnityEngine;

// 거리와 피해량이 유효하면 현재 공격 대상의 위치에 화염 장판을 생성한다.
public class FireAreaSkill : SkillBehaviour
{
    [SerializeField]
    private FireArea _areaPrefab;

    [SerializeField, Min(0f)]
    private float _range = 6f;

    [SerializeField, Min(0.1f)]
    private float _radius = 1.5f;

    [SerializeField, Min(0f)]
    private float _radiusPerLevel = 0.2f; // 레벨당 장판 반경 증가량

    [SerializeField, Min(0.1f)]
    private float _duration = 3f;

    [SerializeField, Min(0.05f)]
    private float _damageInterval = 0.5f;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "FireArea",
        _element = Element.Fire,
        _shape = SkillData.SkillShape.Area,
        _baseDamage = 5f,
        _coolDown = 5f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "적의 발밑에 화염을 남깁니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"장판 반경 {GetRadius(level):0.##}";

    // 시전과 미리보기에 공통으로 사용할 level별 장판의 기본 반경(월드 단위)를 계산한다.
    private float GetRadius(int level) => Mathf.Max(0.1f, _radius + (level - 1) * _radiusPerLevel);

    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled ||
            player == null ||
            !player.CanAct ||
            _areaPrefab == null ||
            _data == null)
        {
            return false;
        }

        Enemy target = player.Target;

        if (target == null ||
            !target.isActiveAndEnabled ||
            target.IsDead)
        {
            return false;
        }

        Vector2 offset =
            target.transform.position - player.transform.position;

        float range = Mathf.Max(0f, _range);

        if (offset.sqrMagnitude > range * range)
        {
            return false;
        }

        float damage = _data.GetDamage();

        if (damage <= 0)
        {
            return false;
        }

        // 현재 카드 레벨을 기준으로 새로 생성할 장판의 반경을 정한다.
        int maxLevel = Mathf.Max(1, _data._maxLevel);
        int level = Mathf.Clamp(_data._level, 1, maxLevel);
        // 장판의 기본 반경(월드 단위)
        float radius = GetRadius(level);

        FireArea area = Instantiate(
            _areaPrefab,
            target.transform.position,
            Quaternion.identity);

        area.Initialize(
            player,
            damage,
            _data._element,
            radius * (1f + player.PlayerState.AreaBonus),
            Mathf.Max(0.1f, _duration * (1f + player.PlayerState.DurationBonus)),
            Mathf.Max(0.05f, _damageInterval), level);

        return true;
    }
}
