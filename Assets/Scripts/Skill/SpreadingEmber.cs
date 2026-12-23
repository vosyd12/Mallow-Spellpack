using UnityEngine;

// 불씨의 직격과 처치에 따른 연쇄 폭발을 관리한다.
[RequireComponent(typeof(SpriteRenderer))]
public class SpreadingEmber : SkillActor
{
    [SerializeField, Min(0.1f)] 
    private float _speed = 9f; // 초당 이동 거리

    [SerializeField, Min(0.1f)]
    private float _radius = 1.6f; // 폭발 반경

    [SerializeField, Min(0f)]
    private float _delay = 0.1f; // 연쇄 단계 간격(초)

    private Vector2 _velocity;

    // 최초 불씨의 발사 방향을 고정한다.
    public void Launch(SkillCast cast, Vector2 direction)
    {
        Begin(cast, 0.23f * cast.Area, 3f * cast.Duration);

        transform.rotation = 
            Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));

        _velocity = direction * (_speed * cast.Speed);
    }

    // 첫 적에 닿을 때까지 직진한다.
    protected override Vector2 PositionAt(float time)
    {
        return Origin + _velocity * time;
    }

    // 직접 처치한 경우에만 이동을 멈추고 연쇄를 시작한다.
    protected override void OnHit(Enemy enemy, Vector2 center)
    {
        Vector2 position = enemy.transform.position;

        if (!Cast.Hit(enemy, _velocity.normalized))
        {
            Finish();
            return;
        }

        enabled = false;

        GetComponent<SpriteRenderer>().enabled = false;
        StartCoroutine(Explode(position));
    }

    // 새로 처치한 위치는 다음 단계로 미룬다. 사망한 적은 Hit에서 제외한다.
    private System.Collections.IEnumerator Explode(Vector2 first)
    {
        var pending = new System.Collections.Generic.Queue<Vector2>();
        pending.Enqueue(first);
        int depth = 0;

        while (pending.Count > 0 && Cast.Active)
        {
            int count = pending.Count;
            for (int i = 0; i < count && Cast.Active; i++)
            {
                Cast.Blast(pending.Dequeue(), 
                           _radius * Cast.Area, 
                           new Color(1f, 0.38f, 0.08f), pending, depth);
            }

            depth++;

            if (pending.Count > 0)
            {
                yield return new WaitForSeconds(_delay);
            }
        }

        Finish();
    }
}
