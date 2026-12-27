using UnityEngine.Pool;

// 전투 시작 전에 서로 다른 인스턴스를 준비하는 풀의 공통 처리다.
internal static class PoolSetup
{
    // pool은 준비할 객체 T의 풀이고 count는 호출자가 정한 초기 수량이다.
    public static void Prewarm<T>(ObjectPool<T> pool, int count) where T : class
    {
        // 초기 수량이 없으면 첫 요청 때 생성한다.
        if (count <= 0)
        {
            return;
        }

        // 하나씩 즉시 반환하면 같은 객체가 다시 나오므로 필요한 수량을 먼저 모두 꺼낸다.
        T[] items = new T[count]; // 반환 전까지 보관할 객체들
        for (int i = 0; i < count; i++) // i는 확보할 객체의 배열 위치
        {
            items[i] = pool.Get();
        }

        // 기존 반환 콜백이 같은 순서로 실행되도록 꺼낸 순서대로 돌려준다.
        for (int i = 0; i < count; i++) // i는 반환할 객체의 배열 위치
        {
            pool.Release(items[i]);
        }
    }
}
