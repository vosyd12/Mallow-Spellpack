using UnityEngine;

// 화면 안의 무작위 위치에 레벨별 개수만큼 마력의 함정을 소환한다.
public class PureTrapSkill : SkillBehaviour
{
    [SerializeField] private PureTrap _markPrefab;

    [SerializeField, Min(1)]
    private int _baseTrapCount = 3; // Lv.1 소환 수

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "PureTrail",
        _element = Element.Pure,
        _shape = SkillData.SkillShape.Area,
        _baseDamage = 12f,
        _coolDown = 7f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "적이 닿으면 발동하는 함정을 놓습니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"함정 {GetTrapCount(level)}개";

    // 시전과 미리보기에 공통으로 사용할 level별 설치할 함정 수를 계산한다.
    private int GetTrapCount(int level) => _baseTrapCount + level - 1;

    // 기본 소환 수에 Lv.1 이후 오른 레벨만큼 함정을 추가한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        // 플레이어가 행동할 수 없거나 스킬 설정이 없으면 시전을 보류한다.
        if (!isActiveAndEnabled || player == null || !player.CanAct ||
            player.IsLevelUpCardOpen || _markPrefab == null || _data == null)
        {
            return false;
        }

        Camera camera = Camera.main;
        float damage = _data.GetDamage();

        // 화면 기준이나 유효한 피해가 없으면 함정을 생성하지 않는다.
        if (camera == null || damage <= 0f)
        {
            return false;
        }

        int maxLevel = Mathf.Clamp(_data._maxLevel, 1, 5);
        int level = Mathf.Clamp(_data._level, 1, maxLevel);
        // 이번 시전에 생성할 함정 수
        int trapCount = GetTrapCount(level);
        Plane groundPlane = new Plane(Vector3.forward, Vector3.zero);
        bool spawnedAny = false;

        for (int i = 0; i < trapCount; i++)
        {
            // 화면 좌표를 전투 평면에 투영하지 못한 경우만 건너뛴다.
            if (!TrySampleSpawnPosition(camera, groundPlane, out Vector3 position))
            {
                continue;
            }

            PureTrap trap = Instantiate(
                _markPrefab, position, Quaternion.identity);
            trap.Initialize(player, damage, _data._element, level);
            spawnedAny = true;
        }

        // 하나도 놓지 못했으면 SkillBehaviour가 쿨다운을 소비하지 않는다.
        return spawnedAny;
    }

    // 화면 안의 무작위 점을 적 점유 여부에 관계없이 전투 평면으로 옮긴다.
    private bool TrySampleSpawnPosition(
        Camera camera, Plane groundPlane, out Vector3 position)
    {
        // 화면의 가로와 세로를 각각 0~1에서 뽑아 광선을 만든다.
        Vector3 viewportPoint = new Vector3(Random.value, Random.value, 0f);
        Ray ray = camera.ViewportPointToRay(viewportPoint);

        // 광선이 전투 평면(z = 0)에 닿지 않으면 사용할 월드 위치가 없다.
        if (!groundPlane.Raycast(ray, out float distance))
        {
            position = default;
            return false;
        }

        // 생성된 함정이 첫 물리 프레임부터 겹친 적을 확인한다.
        position = ray.GetPoint(distance);
        return true;
    }
}
