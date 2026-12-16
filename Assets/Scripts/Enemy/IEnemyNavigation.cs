using UnityEngine;

// 도약을 담당하는 쪽에는 다음 목적지와 직선 접근 가능 여부만 제공한다.
public interface IEnemyNavigation
{
    // 목표에 접근할 다음 경유지를 구한다.
    Vector2 GetWaypoint(Vector2 start, Vector2 target);

    // 직선 도약 중 몸체가 닿기 전까지 이동할 수 있는 지점을 구한다.
    Vector2 LimitTravel(Vector2 start, Vector2 target);
}

// 생성 쪽에서 개별 몬스터의 이동 구현을 알 필요 없이 탐색기를 연결한다.
public interface IEnemyNavigationReceiver
{
    // 이 개체의 이동에 사용할 경로 탐색기를 받는다.
    void SetNavigation(IEnemyNavigation navigation);
}
