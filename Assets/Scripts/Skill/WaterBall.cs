using UnityEngine;

// 가까운 적이 사정거리 안에 들어오면 지정된 발사 위치에서 워터볼을 생성한다.
public class WaterBall : SkillBehaviour
{
    [SerializeField]
    private Bullet _bulletPrefab;

    [SerializeField]
    private Transform _firePos;

    [SerializeField, Min(0f)]
    private float _range = 6f;

    [SerializeField] private WaterPuddle _puddlePrefab;
    [SerializeField, Min(0f)] private float _basePuddleRadius = 1.2f;    // Lv.1 웅덩이 반경(월드 단위)
    [SerializeField, Min(0f)] private float _puddleRadiusPerLevel = 0.2f; // 레벨당 반경 증가량(월드 단위)

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "Waterball",
        _element = Element.Water,
        _shape = SkillData.SkillShape.Projectile,
        _baseDamage = 20f,
        _coolDown = 3f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "물방울이 터진 곳에 웅덩이를 만듭니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"웅덩이 반경 {GetRadius(level):0.##}";

    // 시전과 미리보기에 공통으로 사용할 level별 웅덩이의 기본 반경(월드 단위)를 계산한다.
    private float GetRadius(int level) => (_basePuddleRadius + (level - 1) * _puddleRadiusPerLevel);

    // 가까운 적에게 발사하고 적중하면 발사 시점 레벨의 웅덩이를 만든다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled ||
            player == null ||
            !player.CanAct ||
            enemySpawner == null ||
            _bulletPrefab == null ||
            _firePos == null ||
            _data == null)
        {
            return false;
        }

        // 기존 자동 발동과 동일하게 가장 가까운 적을 찾는다.
        Enemy target = enemySpawner.FindNearestEnemy(player.transform.position);
        if (target == null)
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

        Bullet bullet = Instantiate(
            _bulletPrefab,
            _firePos.position,
            Quaternion.identity);

        // 비행 중 레벨이 올라도 이번 투사체의 피해와 웅덩이 크기는 유지한다.
        int level = Mathf.Clamp(_data._level, 1, Mathf.Max(1, _data._maxLevel));
        // 범위 보너스까지 반영한 웅덩이 반경
        float puddleRadius = GetRadius(level)
            * (1f + player.PlayerState.AreaBonus);
        float durationMultiplier = 1f + player.PlayerState.DurationBonus;

        SkillVfx.Current?.WaterShot(bullet.transform, level);
        bullet.Initialize(target, damage, player, _data._element, hitPosition =>
        {
            // 웅덩이 설정이 비어 있으면 이미 적용된 직접 타격만 유지한다.
            SkillVfx.Current?.Splash(hitPosition, puddleRadius);
            if (_puddlePrefab == null || puddleRadius <= 0f)
            {
                return;
            }

            WaterPuddle puddle = Instantiate(_puddlePrefab, hitPosition, Quaternion.identity);
            puddle.Initialize(puddleRadius, durationMultiplier);
        });

        return true;
    }
}
