using System.Collections.Generic;
using UnityEngine;

// 같은 시전에서 나온 투사체와 후속 폭발은 발사 당시의 피해와 범위를 공유한다.
public sealed class SkillCast
{
    public readonly Player Owner;
    public readonly EnemySpawner Spawner;
    public readonly float Area;
    public readonly float Duration;
    public readonly float Speed;

    private readonly float _damage;
    private readonly Element _element;
    private readonly LineRenderer _trace;
    private readonly int _wave;
    public readonly string Id;
    public readonly int Level;

    public bool Active => Owner != null && Owner.CanAct && Spawner != null &&
        Spawner.CombatVersion == _wave;

    // 시전자 owner의 보너스와 spawner의 전투 번호, data의 피해와 레벨을 시전 시점에 저장한다.
    // trace는 전용 효과가 없을 때 범위를 그리는 선택 프리팹이다.
    public SkillCast(Player owner, EnemySpawner spawner, SkillData data, LineRenderer trace = null)
    {
        Owner = owner;
        Spawner = spawner;
        _wave = spawner.CombatVersion;
        _damage = data.GetDamage();
        _element = data._element;
        _trace = trace;
        Id = data._skillId;
        Level = data.LevelCappedAtFive; // 시전 순간의 연출 레벨을 유지한다.
        Area = 1f + owner.PlayerState.AreaBonus;
        Duration = 1f + owner.PlayerState.DurationBonus;
        Speed = 1f + owner.PlayerState.ProjectileSpeedBonus;
    }

    // player가 카드 선택 중이 아니고 spawner와 data가 준비된 경우 시전을 허용한다.
    public static bool CanStart(Player player, EnemySpawner spawner, SkillData data)
    {
        return player != null &&
            player.CanAct &&
            !player.IsLevelUpCardOpen &&
            spawner != null &&
            data != null;
    }

    // player와 spawner의 준비 상태에 더해 공격용 data에 양수 피해가 있는지 확인한다.
    public static bool Ready(Player player, EnemySpawner spawner, SkillData data)
    {
        return CanStart(player, spawner, data) && data.GetDamage() > 0f;
    }

    // 충돌체 hit의 부모에서 현재 타격할 수 있는 적 enemy를 찾는다.
    public static bool TryGetEnemy(Collider2D hit, out Enemy enemy)
    {
        enemy = hit.GetComponentInParent<Enemy>();
        return enemy != null && enemy.isActiveAndEnabled && enemy.CanAct;
    }

    // 중심이 겹쳐도 발사 방향이 0이 되지 않게 한다.
    public static Vector2 Direction(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;

        return delta.sqrMagnitude > 0.000001f ? delta.normalized : Vector2.right;
    }

    // 공통 피해 경로를 사용하고 이번 타격으로 처치했을 때만 true를 반환한다.
    public bool Hit(Enemy enemy, Vector2 direction, float push = 0f)
    {
        if (!Active || enemy == null || !enemy.isActiveAndEnabled || !enemy.CanAct)
        {
            return false;
        }

        SkillVfx.Current?.Impact(enemy.transform.position, _element);

        if (Id == "ArcaneOrbit") 
        {
            SkillVfx.Current?.OrbitHit(enemy.transform.position);
        }

        enemy.TakePlayerHit(Owner, _damage, direction, _element);

        if (enemy.IsDead)
        {
            return true;
        }

        if (push > 0f && 
            !enemy.EnemyState.IsBoss &&
            enemy.TryGetComponent<SlimeMotion>(out var motion))
        {
            motion.TryKnockback(direction, push * (1f + Owner.PlayerState.KnockbackBonus), 0.16f);
        }

        return false;
    }

    // 스포너 목록은 적마다 한 항목이므로 여러 충돌체를 가진 적도 한 번만 맞는다.
    public void Blast(Vector2 center, float radius, Color color, Queue<Vector2> kills = null, int depth = 0)
    {
        Arc(center, radius, 0f, 360f, color, depth);

        foreach (Enemy enemy in Spawner.SpawnedEnemies)
        {
            if (enemy == null || 
                !enemy.CanAct)
            {
                continue;
            }

            Vector2 position = enemy.transform.position;

            if ((position - center).sqrMagnitude <= radius * radius &&
                Hit(enemy, Direction(center, position)))
            {
                if (kills != null) 
                { 
                    SkillVfx.Current?.Transfer(center, position); 
                }
                kills?.Enqueue(position);
            }
        }
    }

    // 판정과 같은 반경과 각도로 짧은 호를 그린다.
    public void Arc(Vector2 center, float radius, float heading, float angle, Color color, int depth = 0)
    {
        if (SkillVfx.Current != null)
        {
            SkillVfx.Current.Area(Id, Level, center, radius, heading, angle, depth);
            return;
        }

        if (_trace == null)
        {
            return;
        }

        LineRenderer line = Object.Instantiate(_trace, center, Quaternion.identity);

        line.startColor = line.endColor = color;
        line.positionCount = 33;

        for (int i = 0; i <= 32; i++)
        {
            float radians = 
                (heading + angle * (i / 32f - 0.5f)) * Mathf.Deg2Rad;

            line.SetPosition(i, new Vector3(Mathf.Cos(radians), Mathf.Sin(radians)) * radius);
        }

        Object.Destroy(line.gameObject, 0.18f);
    }
}
