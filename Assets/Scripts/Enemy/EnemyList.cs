using System.Collections.Generic;
using UnityEngine;

// 사망 모션이 끝나 실제로 파괴될 때까지 한 자리를 유지한다.
internal sealed class EnemyList
{
    private const int BossSlots = 1; // 일반 적 상한과 별도로 확보하는 보스 자리
    private readonly List<Enemy> _items = new(); // 타깃 선택 순서를 유지하는 생성 순서 목록
    private Enemy _boss; // 현재 보스, 파괴되거나 전투가 정리되면 빈자리로 취급한다.

    public IReadOnlyList<Enemy> Items => _items; // 전투와 스킬이 공유하는 조회용 목록

    // 파괴된 참조만 빼고 살아 있는 적의 순서는 유지한다.
    public void RemoveDestroyed()
    {
        _items.RemoveAll(enemy => enemy == null);
    }

    // normalLimit은 Inspector의 일반 적 상한이다. 보스 자리를 일반 적에게 내주지 않는다.
    public bool CanAddNormal(int normalLimit)
    {
        int normalCount = _items.Count - (_boss != null ? BossSlots : 0); // 보스를 뺀 점유 수
        return normalCount < normalLimit && _items.Count < normalLimit + BossSlots;
    }

    // 일반 적이 normalLimit까지 차도 보스 한 자리가 비어 있으면 허용한다.
    public bool CanAddBoss(int normalLimit)
    {
        return _boss == null && _items.Count < normalLimit + BossSlots;
    }

    // 초기화된 일반 적 enemy를 목록 끝에 등록한다.
    public void Add(Enemy enemy)
    {
        _items.Add(enemy);
    }

    // 경로 설정까지 끝난 boss를 등록하고 중복 소환을 막는다.
    public void AddBoss(Enemy boss)
    {
        _items.Add(boss);
        _boss = boss;
    }

    // 구역 전환 시 먼저 전투 참여를 중지하고 프레임 끝에 적을 파괴한다.
    public void Clear()
    {
        foreach (Enemy enemy in _items) // 기존 구역에서 생성한 적
        {
            if (enemy == null)
            {
                continue;
            }

            enemy.gameObject.SetActive(false);
            Object.Destroy(enemy.gameObject);
        }

        _items.Clear();
        _boss = null;
    }
}
