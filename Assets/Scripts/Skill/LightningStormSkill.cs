using UnityEngine;

// 낙뢰 자동 시전
public class LightningStormSkill : SkillBehaviour
{
    internal const float Duration = 3f; // 타격 분배와 전장 음영에 공통으로 사용하는 시전 시간(초)
    private const float WarningTime = 0.16f; // 붉은 범위를 보여준 뒤 피해가 발생하기까지의 시간(초)
    [SerializeField] private LineRenderer _trace;
    [SerializeField, Min(0.1f)] private float _radius = 1.3f; // 낙뢰 반경(월드 단위)

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "LightningStorm",
        _element = Element.Lightning,
        _shape = SkillData.SkillShape.Area,
        _baseDamage = 14f,
        _coolDown = 8f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => $"전장 곳곳에 {Duration:0.#}초 동안 벼락이 칩니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"낙뢰 {GetGroups(level)}회 x {GetStrikes(level)}개";

    // 시전과 미리보기에 공통으로 사용할 level별 낙뢰 발동 횟수를 계산한다.
    private int GetGroups(int level) => level == 1 ? 3 : level <= 3 ? 5 : 6;

    // 시전과 미리보기에 공통으로 사용할 level별 한 번에 내리는 벼락 수를 계산한다.
    private int GetStrikes(int level) => level < 3 ? 1 : level < 5 ? 2 : 3;

    // 3초 동안 시야 안의 무작위 위치에 낙뢰를 떨어뜨린다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Data.LevelCappedAtFive; // 이번 시전의 1~5단계 효과 레벨
        Camera camera = Camera.main;
        if (camera == null)
        {
            return false;
        }

        SkillVfx.Current?.Storm(camera);
        StartCoroutine(Storm(new SkillCast(player, enemySpawner, Data, _trace), camera, level));

        return true;
    }

    // cast는 시전 정보, camera는 타격 지점의 화면 범위, level은 낙뢰 횟수를 정할 스킬 레벨이다.
    private System.Collections.IEnumerator Storm(SkillCast cast, Camera camera, int level)
    {
        // 3초 동안의 낙뢰 발동 횟수
        int groups = GetGroups(level);
        // 한 번에 내릴 벼락 수
        int strikes = GetStrikes(level);
        float elapsed = 0f; // 카드 선택 시간을 제외한 시전 경과 시간(초)
        float radius = _radius * cast.Area; // 예고와 타격에 공유하는 월드 반경
        var ground = new Plane(Vector3.forward, Vector3.zero); // 화면 좌표를 전장에 투영할 평면
        var targets = new Vector2[strikes]; // 한 번에 예고한 위치를 타격까지 유지한다.
        // group은 이번 시전의 타격 순번이다. 첫 타격만 예고 시간을 확보하고 이후 시각은 유지한다.
        for (int group = 0; group < groups; group++)
        {
            float strikeAt = Mathf.Max(WarningTime, group * Duration / groups); // 시전 시작 기준 타격 시각(초)
            while (cast.Active && (cast.Owner.IsLevelUpCardOpen || elapsed < strikeAt - WarningTime))
            {
                yield return null;
                if (cast.Active && !cast.Owner.IsLevelUpCardOpen)
                {
                    elapsed += Time.deltaTime;
                }
            }

            int count = 0; // 지면 위치가 확정된 낙뢰 수
            // i는 이번에 동시에 떨어질 벼락의 후보 번호다.
            for (int i = 0; i < strikes; i++)
            {
                if (!cast.Active || camera == null)
                {
                    yield break;
                }

                // ray는 무작위 화면 지점에서 쏜 광선, distance는 지면까지의 거리다.
                Ray ray = camera.ViewportPointToRay(new Vector3(Random.value, Random.value, 0f));
                if (ground.Raycast(ray, out float distance))
                {
                    Vector2 center = ray.GetPoint(distance); // 카메라가 이동해도 고정할 착탄 중심
                    targets[count++] = center;
                    SkillVfx.Current?.Warning(center, radius, WarningTime);
                }
            }

            // 예고한 위치를 바꾸지 않고 타격 시각까지 기다린다.
            while (cast.Active && (cast.Owner.IsLevelUpCardOpen || elapsed < strikeAt))
            {
                yield return null;
                if (cast.Active && !cast.Owner.IsLevelUpCardOpen)
                {
                    elapsed += Time.deltaTime;
                }
            }

            // i는 예고를 마친 착탄점의 배열 인덱스다.
            for (int i = 0; i < count; i++)
            {
                if (!cast.Active || camera == null)
                {
                    yield break;
                }
                Strike(cast, targets[i], radius);
            }
        }
    }

    // 직접 타격 범위 밖의 적도 같은 물웅덩이에 있으면 한 번 감전된다.
    private void Strike(SkillCast cast, Vector2 center, float radius)
    {
        Color color = new Color(1f, 0.89f, 0.25f);
        cast.Arc(center, radius, 0f, 360f, color);
        WaterPuddle.ShowConduction(center, radius);
        if (SkillVfx.Current == null && _trace != null)
        {
            LineRenderer bolt = Instantiate(_trace, center, Quaternion.identity);
            bolt.startColor = bolt.endColor = color;
            bolt.positionCount = 5;
            bolt.SetPosition(0, Vector3.zero);
            bolt.SetPosition(1, new Vector3(0.35f, 1.1f));
            bolt.SetPosition(2, new Vector3(-0.18f, 1f));
            bolt.SetPosition(3, new Vector3(0.3f, 2.1f));
            bolt.SetPosition(4, new Vector3(0f, 5f));
            Destroy(bolt.gameObject, 0.16f);
        }

        foreach (Enemy enemy in cast.Spawner.SpawnedEnemies)
        {
            if (enemy == null || !enemy.CanAct)
            {
                continue;
            }

            Vector2 position = enemy.transform.position;
            if ((position - center).sqrMagnitude <= radius * radius ||
                WaterPuddle.Conducts(center, radius, position))
            {
                cast.Hit(enemy, SkillCast.Direction(center, position));
            }
        }
    }
}
