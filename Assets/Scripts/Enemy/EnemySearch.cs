using System.Collections.Generic;
using UnityEngine;

// 생성 순서대로 후보를 검사하며 일반 탐색과 연쇄 번개의 동률 규칙을 구분한다.
internal static class EnemySearch
{
    // enemies 중 origin에서 가장 가까운 생존 적을 반환한다.
    public static Enemy FindNearest(IReadOnlyList<Enemy> enemies, Vector2 origin)
    {
        return Find(enemies, origin, float.MaxValue, null);
    }

    // enemies에서 origin 기준 range(월드 단위) 안에 있고 이번 줄의 hit 목록에 없는 적을 찾는다.
    public static Enemy FindChainTarget(IReadOnlyList<Enemy> enemies, Vector2 origin,
        float range, HashSet<Enemy> hit)
    {
        return Find(enemies, origin, range * range, hit);
    }

    // enemies는 등록 순서, origin은 거리 기준, limitSquared는 현재 허용하는 최대 거리 제곱이다.
    // hit가 없으면 일반 탐색이고, 있으면 연쇄 중 이미 맞은 적을 제외한다.
    private static Enemy Find(IReadOnlyList<Enemy> enemies, Vector2 origin,
        float limitSquared, HashSet<Enemy> hit)
    {
        Enemy nearest = null; // 끝까지 후보가 없으면 시전을 보류하도록 null을 돌려준다.
        bool chain = hit != null; // 연쇄는 행동 가능 여부와 사거리 경계를 별도로 검사한다.

        for (int i = 0; i < enemies.Count; i++) // i는 등록 순서
        {
            Enemy enemy = enemies[i]; // 이번 거리 비교 대상
            if (enemy == null || !enemy.isActiveAndEnabled)
            {
                continue;
            }

            // 일반 공격은 사망 여부만, 연쇄는 전투 가능 상태와 이전 타격까지 확인한다.
            if (chain ? (!enemy.CanAct || hit.Contains(enemy)) : enemy.IsDead)
            {
                continue;
            }

            float distanceSquared = ((Vector2)enemy.transform.position - origin).sqrMagnitude; // 평면 거리 제곱
            // 연쇄는 반경 경계를 포함하고 동률이면 마지막 적, 일반 공격은 첫 적을 유지한다.
            if (chain ? distanceSquared > limitSquared : distanceSquared >= limitSquared)
            {
                continue;
            }

            nearest = enemy;
            limitSquared = distanceSquared;
        }

        return nearest;
    }
}
