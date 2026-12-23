using UnityEngine;

// 낙뢰 자동 시전
public class LightningStormSkill : SkillBehaviour
{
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

    // 3초 동안 시야 안의 무작위 위치에 낙뢰를 떨어뜨린다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Mathf.Clamp(Data._level, 1, 5);
        Camera camera = Camera.main;
        if (camera == null)
        {
            return false;
        }

        SkillVfx.Current?.Storm(camera);
        StartCoroutine(Storm(new SkillCast(player, enemySpawner, Data, _trace), camera, level));

        return true;
    }

    // 누적 대기 오차 없이 3초 동안 3·5·10·12·18회의 낙뢰를 분배한다.
    private System.Collections.IEnumerator Storm(SkillCast cast, Camera camera, int level)
    {
        int groups = level == 1 ? 3 : level <= 3 ? 5 : 6;
        int strikes = level < 3 ? 1 : level < 5 ? 2 : 3;
        float elapsed = 0f;
        float radius = _radius * cast.Area;
        var ground = new Plane(Vector3.forward, Vector3.zero);
        var targets = new Vector2[strikes];
        for (int group = 0; group < groups; group++)
        {
            while (cast.Active && (cast.Owner.IsLevelUpCardOpen || elapsed < group * 3f / groups - .14f))
            {
                yield return null;
                if (cast.Active && !cast.Owner.IsLevelUpCardOpen)
                {
                    elapsed += Time.deltaTime;
                }
            }

            int count = 0;
            for (int i = 0; i < strikes; i++)
            {
                if (!cast.Active || camera == null)
                {
                    yield break;
                }

                Ray ray = camera.ViewportPointToRay(new Vector3(Random.value, Random.value, 0f));
                if (ground.Raycast(ray, out float distance))
                {
                    Vector2 center = ray.GetPoint(distance);
                    targets[count++] = center;
                    if (group > 0) SkillVfx.Current?.Warning(center, radius);
                }
            }

            // 첫 낙뢰는 즉시 발동하고, 이후에는 기존 타격 시각 직전에 위치만 미리 알린다.
            while (cast.Active && (cast.Owner.IsLevelUpCardOpen || elapsed < group * 3f / groups))
            {
                yield return null;
                if (cast.Active && !cast.Owner.IsLevelUpCardOpen)
                {
                    elapsed += Time.deltaTime;
                }
            }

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
