
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// 속성별 착지 효과를 재사용하고 스테이지 초기화 시 재생 중인 효과를 정리한다.
// 도메인 재로드를 꺼도 이전 플레이의 정적 상태가 다음 실행에 남지 않도록 초기화한다.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class LandingDustPool : MonoBehaviour
{
    [Serializable]
    private class ElementDust
    {
        public Element Element;
        public LandingDust Prefab;
    }

    [SerializeField]
    private ElementDust[] _elementDusts;

    [SerializeField]
    private LandingDust _attackImpactPrefab;

    [Header("슬라임 크기별 착지 이펙트 배율")]
    [SerializeField, Min(0.01f)]
    private float _smallDustScale = 0.65f;

    [SerializeField, Min(0.01f)]
    private float _mediumDustScale = 1f;

    [SerializeField, Min(0.01f)]
    private float _largeDustScale = 1.45f;

    [SerializeField, Min(0)]
    private int _prewarmCountPerElement = 6;

    [SerializeField, Min(1)]
    private int _maxPoolSizePerElement = 16;

    public static LandingDustPool Instance { get; private set; }
    private readonly Dictionary<Element, ObjectPool<LandingDust>> _pools =
        new Dictionary<Element, ObjectPool<LandingDust>>();
    private ObjectPool<LandingDust> _attackImpactPool;

    private void Awake()
    {
        Instance = this;

        foreach (ElementDust entry in _elementDusts)
        {
            if (entry == null ||
                entry.Prefab == null ||
                entry.Element == Element.Max)
            {
                Debug.LogError("착지 효과의 속성과 Prefab을 확인하세요.", this);
                continue;
            }

            if (_pools.ContainsKey(entry.Element))
            {
                Debug.LogError(
                    $"착지 효과의 속성이 중복되었습니다: {entry.Element}",
                    this);

                continue;
            }

            ObjectPool<LandingDust> pool = CreatePool(entry.Prefab);

            _pools.Add(entry.Element, pool);
            Prewarm(pool);
        }

        if (_attackImpactPrefab != null)
        {
            _attackImpactPool = CreatePool(_attackImpactPrefab);
            Prewarm(_attackImpactPool);
        }
    }

    private ObjectPool<LandingDust> CreatePool(LandingDust prefab)
    {
        ObjectPool<LandingDust> pool = null;

        pool = new ObjectPool<LandingDust>(
            createFunc: () =>
            {
                LandingDust dust = Instantiate(prefab, transform);

                dust.SetPool(pool);
                dust.gameObject.SetActive(false);

                return dust;
            },
            actionOnRelease: dust =>
            {
                dust.gameObject.SetActive(false);
                dust.transform.localScale = prefab.transform.localScale;
            },
            actionOnDestroy: dust => Destroy(dust.gameObject),
            defaultCapacity: _prewarmCountPerElement,
            maxSize: _maxPoolSizePerElement);

        return pool;
    }

    private void Prewarm(ObjectPool<LandingDust> pool)
    {
        int count = Mathf.Min(
            _prewarmCountPerElement,
            _maxPoolSizePerElement);

        LandingDust[] prepared = new LandingDust[count];

        for (int i = 0; i < prepared.Length; i++)
        {
            prepared[i] = pool.Get();
        }

        for (int i = 0; i < prepared.Length; i++)
        {
            pool.Release(prepared[i]);
        }
    }

    public void Play(
        Element element,
        Vector3 position,
        float landingSpeed,
        int particleCount,
        float spreadMultiplier = 1f,
        EnemySize size = EnemySize.Medium)
    {
        if (!_pools.TryGetValue(element, out ObjectPool<LandingDust> pool))
        {
            Debug.LogWarning(
                $"등록되지 않은 착지 효과입니다: {element}",
                this);

            return;
        }

        float sizeMultiplier = size switch
        {
            EnemySize.Small => _smallDustScale,
            EnemySize.Large => _largeDustScale,
            _ => _mediumDustScale
        };

        LandingDust dust = pool.Get();
        dust.transform.position = position;
        // 풀에서 기본 배율로 꺼내고 자식 지면 파티클도 부모 크기를 따르게 한다.
        dust.transform.localScale *= sizeMultiplier;
        dust.gameObject.SetActive(true);
        dust.Play(landingSpeed, particleCount, spreadMultiplier);
    }

    public void PlayAttackImpact(Vector3 position, float hitRadius)
    {
        if (_attackImpactPool == null || hitRadius <= 0f)
        {
            return;
        }

        LandingDust impact = _attackImpactPool.Get();
        impact.transform.position = position;
        impact.transform.localScale = Vector3.one * (hitRadius * 2f);
        impact.gameObject.SetActive(true);
        impact.PlayBurst(1);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        foreach (ObjectPool<LandingDust> pool in _pools.Values)
        {
            pool.Clear();
        }

        _pools.Clear();
        _attackImpactPool?.Clear();
    }

    public void ClearActiveEffects()
    {
        LandingDust[] effects =
            GetComponentsInChildren<LandingDust>(true);

        foreach (LandingDust effect in effects)
        {
            effect.StopAndReturn();
        }
    }
}
