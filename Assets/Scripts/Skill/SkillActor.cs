using System.Collections.Generic;
using UnityEngine;

// 이동하는 스킬은 이전 위치부터 다음 위치까지 검사해 빠른 투사체의 관통 누락을 줄인다.
public abstract class SkillActor : MonoBehaviour
{
    private readonly List<RaycastHit2D> _hits = new();
    private readonly List<Collider2D> _overlaps = new();
    private Dictionary<Enemy, float> _nextHit;
    private float _contactRadius;
    private SpriteRenderer _body;
    private float _nextTrail;
    private bool _finished;

    protected abstract Vector2 PositionAt(float time);
    protected abstract void OnHit(Enemy enemy, Vector2 center);

    protected SkillCast Cast { get; private set; }
    protected Vector2 Origin { get; private set; }
    protected float Age { get; private set; }
    protected float Lifetime { get; private set; }

    // collider가 이 스킬의 진행을 막으면 true를 반환한다. 기본 공격은 지형을 통과한다.
    protected virtual bool IsBlockedBy(Collider2D collider) => false;

    // cast는 시전 정보, radius는 월드 단위 판정 반경, lifetime은 유지 시간(초)이다.
    // visual은 본체가 자식에 있을 때 이동 효과가 따라갈 렌더러다.
    protected void Begin(SkillCast cast, float radius, float lifetime, SpriteRenderer visual = null)
    {
        Cast = cast;
        _body = visual != null ? visual : GetComponent<SpriteRenderer>();

        Origin = transform.position;
        Lifetime = lifetime;
        _contactRadius = radius;
        transform.localScale *= radius * 2f;
    }

    // 카드 선택 중에는 정지하고 전투가 끝나면 남은 공격을 정리한다.
    protected void FixedUpdate()
    {
        if (_finished || 
            Cast == null || 
            !Cast.Active || 
            Age >= Lifetime)
        {
            Finish();
            return;
        }

        if (Cast.Owner.IsLevelUpCardOpen)
        {
            return;
        }

        Age += Time.fixedDeltaTime;
        Vector2 before = transform.position;
        Vector2 next = PositionAt(Age);

        if (_finished)
        {
            return;
        }

        transform.position = next;

        if (_body && Age >= _nextTrail)
        {
            _nextTrail = Age + 0.05f;
            SkillVfx.Current?.Travel(Cast.Id, _body, Age, Cast.Level);
        }

        Vector2 delta = next - before;
        var filter = new ContactFilter2D { useTriggers = true };

        if (delta.sqrMagnitude < 0.000001f)
        {
            Physics2D.OverlapCircle(next, _contactRadius, filter, _overlaps);

            foreach (Collider2D collider in _overlaps)
            {
                if (Contact(collider, next))
                {
                    break;
                }
            }
            return;
        }

        Physics2D.CircleCast(before, _contactRadius, delta.normalized, filter, _hits, delta.magnitude);

        foreach (RaycastHit2D hit in _hits)
        {
            if (Contact(hit.collider, hit.centroid))
            {
                break;
            }
        }
    }

    // collider는 접촉 대상, center는 접촉 시점의 공격 중심이다. true이면 이후 판정을 중단한다.
    private bool Contact(Collider2D collider, Vector2 center)
    {
        // 이동 경로에서 장애물을 먼저 만났다면 그 뒤의 적까지 타격하지 않는다.
        if (IsBlockedBy(collider))
        {
            Finish();
            return true;
        }

        Enemy enemy = collider.GetComponentInParent<Enemy>();

        if (enemy != null && 
            enemy.isActiveAndEnabled && 
            enemy.CanAct)
        {
            OnHit(enemy, center);
        }

        return _finished || !enabled || !Cast.Active;
    }

    // 여러 충돌체가 겹쳐도 적 한 명의 다음 타격 시각은 하나만 둔다.
    protected void RepeatHit(Enemy enemy, Vector2 center, float delay)
    {
        _nextHit ??= new Dictionary<Enemy, float>();

        if (_nextHit.TryGetValue(enemy, out float next) && Age < next)
        {
            return;
        }

        _nextHit[enemy] = Age + delay;
        Cast.Hit(enemy, SkillCast.Direction(center, enemy.transform.position));
    }

    // Destroy가 프레임 끝에 실행되기 전에 추가 판정을 막는다.
    protected void Finish()
    {
        if (Cast != null && Cast.Active && Cast.Id == "WanderingTornado" && Age >= Lifetime)
            SkillVfx.Current?.Disperse(transform.position);
        _finished = true;
        Destroy(gameObject);
    }
}
