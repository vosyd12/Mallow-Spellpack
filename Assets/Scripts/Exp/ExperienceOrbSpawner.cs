using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// 경험치 구슬의 생성, 활성 개수 제한, 순환 교체와 풀 반환을 관리한다.
public class ExperienceOrbSpawner : MonoBehaviour
{
    [Header("경험치 구슬 설정")]
    [SerializeField]
    private ExperienceOrb _orbPrefab;

    [Header("경험치 획득 연출")]
    [SerializeField, Min(0f)]
    private float _pickupEffectInterval = 0.1f; // 획득 효과 최소 재생 간격(초)

    [SerializeField]
    private ExperienceReward _experienceReward;

    [SerializeField, Min(0.1f)]
    private float _orbLifetime = 5f;       // 구슬 유지 시간(초)

    [Header("오브젝트 풀 설정")]
    [SerializeField, Min(0)]
    private int _initialPoolSize = 30;     // 초기 생성 구슬 개수

    [SerializeField, Min(1)]
    private int _maxActiveOrbCount = 100;  // 맵에 동시에 존재할 수 있는 최대 구슬 개수

    private ObjectPool<ExperienceOrb> _pool;        // 비활성 구슬 보관 및 재사용

    private readonly List<ExperienceOrb> _activeOrbs = new();   // 활성 구슬의 생성 순서 관리

    private readonly List<ExperienceOrb> _pendingReleaseOrbs = new();

    private Action<ExperienceOrb> _releaseCallback;

    public int ActiveCount => _activeOrbs.Count;

    public int InactiveCount => _pool?.CountInactive ?? 0;

    public int TotalCount => _pool?.CountAll ?? 0;

    private float _nextPickupEffectTime;

    // 경험치 구슬 생성에 필요한 참조를 확인하고 풀을 초기화한다.
    private void Awake()
    {
        // 필수 참조가 없으면 잘못된 구슬 생성을 방지한다.
        if (_orbPrefab == null || 
            _experienceReward == null)
        {
            Debug.LogError(
                "ExperienceOrbSpawner의 프리팹과 경험치 설정을 확인하세요.",
                this);

            enabled = false;
            return;
        }

        int initialSize = Mathf.Clamp(
            _initialPoolSize,
            0,
            _maxActiveOrbCount);

        // 반복 생성 시 동일한 반환 콜백을 재사용한다.
        _releaseCallback = ReleaseOrb;

        _activeOrbs.Capacity = _maxActiveOrbCount;

        _pool = new ObjectPool<ExperienceOrb>(
            createFunc: CreateOrb,              // 풀에 구슬이 부족하면 신규 생성
            actionOnGet: null,                  // 풀에서 구슬을 꺼낼 때 호출
            actionOnRelease: OnReleaseOrb,      // 풀에 구슬을 반환할 때 호출
            actionOnDestroy: DestroyOrb,        // 풀에서 구슬을 제거할 때 호출
            collectionCheck: true,              // 중복 반환 검사
            defaultCapacity: initialSize,       // 초기 내부 저장 공간
            maxSize: _maxActiveOrbCount);       // 반환된 비활성 객체의 최대 보관 개수

        Prewarm(initialSize);
    }

    // 획득 후 남은 잔상과 파티클이 종료된 구슬을 풀로 반환한다.
    private void LateUpdate()
    {
        // 반환 대기 중인 구슬이 없으면 추가 검사를 생략한다.
        if (_pendingReleaseOrbs.Count == 0)
        {
            return;
        }

        for (int i = _pendingReleaseOrbs.Count - 1; i >= 0; i--)
        {
            ExperienceOrb orb = _pendingReleaseOrbs[i];

            // 잔상이나 파티클이 남아 있으면 다음 프레임에 다시 확인한다.
            if (orb.Visual != null &&
                orb.Visual.HasRemainingEffects())
            {
                continue;
            }

            _pendingReleaseOrbs.RemoveAt(i);

            _pool.Release(orb);
        }
    }

    // 새로운 구슬을 생성하고 초기화 전까지 비활성 상태로 유지한다.
    private ExperienceOrb CreateOrb()
    {
        ExperienceOrb orb = Instantiate(_orbPrefab, transform);

        orb.gameObject.SetActive(false);

        return orb;
    }

    // 전투 시작 시 필요한 수량만큼 구슬을 미리 생성한다.
    private void Prewarm(int count)
    {
        // 초기 생성 수량이 없으면 첫 생성 요청부터 풀을 확장한다.
        if (count <= 0)
        {
            return;
        }

        ExperienceOrb[] orbs = new ExperienceOrb[count];

        // 필요한 구슬을 모두 확보한 후 한꺼번에 반환한다.
        for (int i = 0; i < count; i++)
        {
            orbs[i] = _pool.Get();
        }

        for (int i = 0; i < count; i++)
        {
            _pool.Release(orbs[i]);
        }
    }

    // 몬스터 사망 정보와 스테이지 진행도를 기준으로 구슬을 생성한다.
    public void Spawn(
        Vector3 position,
        EnemySize size,
        bool isBoss,
        int clearedStages,
        Player player)
    {
        // 초기화되지 않았거나 플레이어가 사망한 경우 생성을 중단한다.
        if (!isActiveAndEnabled ||
            _pool == null ||
            player == null ||
            player.IsDead)
        {
            return;
        }

        // 몬스터 크기와 스테이지 클리어 횟수로 지급량을 결정한다.
        int experience = _experienceReward.Calculate(
            size,
            isBoss,
            clearedStages);

        // 지급할 경험치가 없으면 기존 활성 구슬을 유지한다.
        if (experience <= 0)
        {
            return;
        }

        // 최대 개수에 도달하면 오래된 구슬부터 회수해 자리를 확보한다.
        while (_activeOrbs.Count >= _maxActiveOrbCount)
        {
            // 모든 구슬이 흡수 중이면 기존 흡수를 보호하고 생성을 생략한다.
            if (!TryReleaseOldestOrb())
            {
                return;
            }
        }

        ExperienceOrb orb = _pool.Get();

        // 반환 순서를 추적할 수 있도록 생성 순서대로 등록한다.
        _activeOrbs.Add(orb);

        orb.Initialize(
            player,
            position,
            experience,
            _orbLifetime,
            _releaseCallback);

        // 구슬 크기와 이전 시각 효과를 몬스터 정보에 맞춰 초기화한다.
        if (orb.Visual != null)
        {
            orb.Visual.Initialize(size, isBoss);
        }

    }

    // 생성 순서대로 탐색하여 흡수 중이지 않은 가장 오래된 구슬을 회수한다.
    private bool TryReleaseOldestOrb()
    {
        for (int i = 0; i < _activeOrbs.Count; i++)
        {
            ExperienceOrb orb = _activeOrbs[i];

            // 흡수 중이거나 이미 반환 처리 중인 구슬은 교체하지 않는다.
            if (!orb.IsActive || orb.IsAttracting)
            {
                continue;
            }

            // 구슬의 반환 메서드를 통해 상태와 활성 목록을 함께 정리한다.
            orb.Release();

            return true;
        }

        return false;
    }

    // orb는 활성 목록에서 제거할 구슬이다. 획득 여부에 따라 반환 시점을 결정한다.
    private void ReleaseOrb(ExperienceOrb orb)
    {
        // 이미 반환된 구슬은 중복 처리하지 않는다.
        if (orb == null || 
            !_activeOrbs.Remove(orb))
        {
            return;
        }

        // 획득한 구슬은 잔여 효과가 끝날 때까지 활성 상태를 유지한다.
        if (orb.WasCollected && orb.Visual != null)
        {
            bool playPickupEffects =
                Time.time >= _nextPickupEffectTime;

            // 동시에 여러 구슬을 획득해도 발광 효과가 과도하게 겹치지 않도록 한다.
            if (playPickupEffects)
            {
                    // 기존 획득 연출의 간격을 공유해 한꺼번에 흡수해도 화면 밝기가 누적되지 않는다.
                    SkillVfx.Current?.CollectOrb(orb.transform.position);
                _nextPickupEffectTime =
                    Time.time + _pickupEffectInterval;
            }

            orb.Visual.PlayCollection(playPickupEffects);

            _pendingReleaseOrbs.Add(orb);
            return;
        }

        // 수명 만료와 강제 회수는 즉시 풀로 반환한다.
        _pool.Release(orb);
    }

    // 이전 구슬의 시각 효과를 정리하고 비활성 상태로 반환한다.
    private void OnReleaseOrb(ExperienceOrb orb)
    {
        // 재사용 시 이전 위치의 잔상과 입자가 남지 않도록 초기화한다.
        if (orb.Visual != null)
        {
            orb.Visual.ResetEffects();
        }

        orb.gameObject.SetActive(false);
    }

    // 풀의 보관 한도를 초과하거나 풀이 정리될 때 구슬을 제거한다.
    private void DestroyOrb(ExperienceOrb orb)
    {
        // 이미 제거된 구슬은 다시 제거하지 않는다.
        if (orb != null)
        {
            Destroy(orb.gameObject);
        }
    }

    // 회차 종료 시 활성 구슬과 잔여 연출을 모두 정리한다.
    public void ClearAll()
    {
        // 획득되지 않은 활성 구슬을 먼저 반환한다.
        for (int i = _activeOrbs.Count - 1; i >= 0; i--)
        {
            _activeOrbs[i].Release();
        }

        // 획득 연출이 진행 중인 구슬도 즉시 풀로 반환한다.
        for (int i = _pendingReleaseOrbs.Count - 1; i >= 0; i--)
        {
            _pool.Release(_pendingReleaseOrbs[i]);
        }

        _pendingReleaseOrbs.Clear();

        _nextPickupEffectTime = 0f;
    }


    // 생성기가 제거될 때 관리 목록과 오브젝트 풀을 정리한다.
    private void OnDestroy()
    {
        _activeOrbs.Clear();
        _pendingReleaseOrbs.Clear();

        _pool?.Dispose();

        _releaseCallback = null;
    }
}
