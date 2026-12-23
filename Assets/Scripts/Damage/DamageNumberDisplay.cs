using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// 피해 숫자의 생성, 스타일 선택과 오브젝트 풀을 관리한다.
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
// 도메인 재로드를 꺼도 이전 플레이의 정적 상태가 다음 실행에 남지 않도록 초기화한다.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class DamageNumberDisplay : MonoBehaviour
{
    private static DamageNumberDisplay _activeDisplay;

    [Header("피해 숫자 프리팹")]
    [SerializeField]
    private DamageNumberVisual _labelPrefab;

    [Header("피해 숫자 풀 설정")]
    [SerializeField, Min(0)]
    private int _initialPoolSize = 40;      // 초기 피해 숫자 생성 개수

    [SerializeField, Min(1)]
    private int _maxActiveCount = 120;      // 최대 활성 피해 숫자 개수

    [Header("피해 숫자 생성 위치")]
    [SerializeField]
    private Vector3 _spawnOffset =
        new Vector3(0f, 0.2f, 0f);         // 전달받은 위치 기준 추가 보정값

    [SerializeField, Min(0f)]
    private float _edgeMargin = 0.018f;    // 화면 짧은 변 기준 여백 비율

    [SerializeField, Min(0f)]
    private float _labelGap = 0.008f;      // 화면 짧은 변 기준 숫자 간격 비율

    [SerializeField, Range(0.1f, 0.5f)]
    private float _maxSeparation = 0.36f;  // 화면 짧은 변 기준 최대 분산 거리 비율

    private readonly List<Rect> _occupied = new();

    [Header("피해 숫자 연출 설정")]
    [SerializeField]
    private DamageNumberStyle _normalStyle = new();     // 일반 피해

    [SerializeField]
    private DamageNumberStyle _weakStyle = new();       // 약점 피해

    [SerializeField]
    private DamageNumberStyle _resistStyle = new();     // 저항 피해

    [SerializeField]
    private DamageNumberStyle _criticalStyle = new();   // 치명타 피해

    [Header("추가 파티클 설정")]
    [SerializeField, Min(0)]
    private int _maxParticleCount = 20;     // 최대 동시 재생 파티클 시스템 개수

    private ObjectPool<DamageNumberVisual> _pool;

    private readonly List<DamageNumberVisual>
        _activeNumbers = new();

    private readonly Dictionary<
        ParticleSystem,
        ObjectPool<ParticleSystem>> _particlePools = new();

    private readonly List<ActiveParticle>
        _activeParticles = new();

    private Action<DamageNumberVisual> _releaseCallback;

    private Action<ParticleSystem, Vector3> _particleCallback;

    // 재생 중인 파티클과 반환할 오브젝트 풀을 함께 보관한다.
    private readonly struct ActiveParticle
    {
        public ParticleSystem Instance { get; }

        public ObjectPool<ParticleSystem> Pool { get; }

        // 파티클 인스턴스와 해당 인스턴스의 풀을 저장한다.
        public ActiveParticle(
            ParticleSystem instance,
            ObjectPool<ParticleSystem> pool)
        {
            Instance = instance;
            Pool = pool;
        }
    }

    // 피해 숫자 프리팹을 확인하고 오브젝트 풀을 생성한다.
    private void Awake()
    {
        // 프리팹이 연결되지 않으면 잘못된 풀 생성을 방지한다.
        if (_labelPrefab == null)
        {
            Debug.LogError(
                "피해 숫자 프리팹이 연결되지 않았습니다.",
                this);

            enabled = false;
            return;
        }

        _releaseCallback = ReleaseNumber;
        _particleCallback = PlayParticle;

        InitializePool();
    }

    // 현재 활성화된 피해 숫자 관리자를 등록한다.
    private void OnEnable()
    {
        _activeDisplay = this;
    }

    // 비활성화 시 재생 중인 숫자와 파티클을 모두 반환한다.
    private void OnDisable()
    {
        // 현재 관리자가 등록된 경우에만 참조를 해제한다.
        if (_activeDisplay == this)
        {
            _activeDisplay = null;
        }

        ReleaseAllNumbers();
        ReleaseAllParticles();
    }

    // 관리자가 제거될 때 보관 중인 풀 오브젝트를 정리한다.
    private void OnDestroy()
    {
        _pool?.Clear();

        foreach (ObjectPool<ParticleSystem> pool
                 in _particlePools.Values)
        {
            pool.Clear();
        }

        _particlePools.Clear();
    }

    // 재생이 종료된 파티클을 확인하고 해당 풀로 반환한다.
    private void Update()
    {
        for (int i = _activeParticles.Count - 1; i >= 0; i--)
        {
            ActiveParticle particle = _activeParticles[i];

            // 자식 파티클까지 재생이 끝난 경우에만 회수한다.
            if (!particle.Instance.IsAlive(true))
            {
                particle.Pool.Release(particle.Instance);

                _activeParticles.RemoveAt(i);
            }
        }
    }

    // 피해 숫자 오브젝트 풀을 생성하고 초기 개수를 확보한다.
    private void InitializePool()
    {
        int maxCount = Mathf.Max(1, _maxActiveCount);

        int initialCount = Mathf.Clamp(
            _initialPoolSize,
            0,
            maxCount);

        _pool = new ObjectPool<DamageNumberVisual>(
            createFunc: CreateNumber,
            actionOnGet: GetNumber,
            actionOnRelease: ResetNumber,
            actionOnDestroy: DestroyNumber,
            collectionCheck: true,
            defaultCapacity: initialCount,
            maxSize: maxCount);

        _activeNumbers.Capacity = maxCount;

        // 서로 다른 인스턴스를 확보한 뒤 한 번에 반환한다.
        for (int i = 0; i < initialCount; i++)
        {
            _activeNumbers.Add(_pool.Get());
        }

        ReleaseAllNumbers();
    }

    // 풀에 여유가 없을 때 새로운 피해 숫자를 생성한다.
    private DamageNumberVisual CreateNumber()
    {
        DamageNumberVisual visual = Instantiate(
            _labelPrefab,
            transform);

        return visual;
    }

    // 풀에서 가져온 피해 숫자를 활성화한다.
    private void GetNumber(DamageNumberVisual visual)
    {
        visual.gameObject.SetActive(true);
    }

    // 반환된 피해 숫자의 연출 상태를 초기화한다.
    private void ResetNumber(DamageNumberVisual visual)
    {
        visual.ResetVisual();

        visual.gameObject.SetActive(false);
    }

    // 풀의 보관 한도를 초과한 피해 숫자를 제거한다.
    private void DestroyNumber(DamageNumberVisual visual)
    {
        // 씬 종료 과정에서 이미 제거된 객체는 건너뛴다.
        if (visual != null)
        {
            Destroy(visual.gameObject);
        }
    }

    // 피해량과 판정 결과를 현재 활성화된 관리자에 전달한다.
    public static void Show(
        Vector3 position,
        int damage,
        DamageResult? result = null)
    {
        // 표시할 관리자나 실제 피해가 없으면 생성을 종료한다.
        if (_activeDisplay == null ||
            _activeDisplay._pool == null ||
            damage <= 0)
        {
            return;
        }

        _activeDisplay.ShowInternal(
            position,
            damage,
            result);
    }

    // 피해 종류에 맞는 스타일을 선택하고 숫자 연출을 시작한다.
    private void ShowInternal(
        Vector3 position,
        int damage,
        DamageResult? result)
    {
        int maxCount = Mathf.Max(1, _maxActiveCount);

        // 최대 활성 개수에 도달하면 가장 오래된 숫자부터 회수한다.
        while (_activeNumbers.Count >= maxCount)
        {
            ReleaseNumber(_activeNumbers[0]);
        }

        DamageNumberStyle style = GetStyle(result);

        DamageNumberVisual visual = _pool.Get();

        _activeNumbers.Add(visual);

        visual.Initialize(
            position + _spawnOffset,
            damage,
            style,
            _releaseCallback,
            _particleCallback);
    }

    // 카메라 추적과 개별 숫자 애니메이션 이후 최신 타격부터 배치한다.
    private void LateUpdate()
    {
        // 피해 숫자가 없으면 화면 영역 계산을 생략한다.
        if (_activeNumbers.Count == 0)
        {
            return;
        }

        Camera cam = Camera.main;

        // 현재 전투는 XY 평면을 바라보는 직교 카메라를 사용한다.
        if (cam == null || !cam.orthographic || cam.pixelHeight <= 0)
        {
            return;
        }

        Rect pixels = cam.pixelRect;
        Rect safe = cam.targetTexture == null ? Screen.safeArea : pixels;
        float unit = 2f * cam.orthographicSize / cam.pixelHeight;
        float side = Mathf.Min(pixels.width, pixels.height);
        float margin = side * Mathf.Min(_edgeMargin, 0.2f);
        Vector2 center = cam.transform.position;
        Vector2 min = Vector2.Max(pixels.min, safe.min) + Vector2.one * margin;
        Vector2 max = Vector2.Min(pixels.max, safe.max) - Vector2.one * margin;

        // 화면 회전 도중 유효한 영역이 없으면 다음 프레임에 다시 계산한다.
        if (max.x <= min.x || max.y <= min.y)
        {
            return;
        }

        Rect view = new Rect(center + (min - pixels.center) * unit, (max - min) * unit);
        float gap = side * unit * _labelGap;
        float radius = side * unit * _maxSeparation;
        _occupied.Clear();

        for (int i = _activeNumbers.Count - 1; i >= 0; i--)
        {
            DamageNumberVisual visual = _activeNumbers[i];
            Rect rect = visual.GetDisplayRect();

            // 등장 시 크게 확대되는 긴 숫자도 양쪽이 잘리지 않도록 축소한다.
            if (rect.width > view.width || rect.height > view.height)
            {
                visual.FitToView(Mathf.Min(view.width / rect.width, view.height / rect.height));
                rect = visual.GetDisplayRect();
            }

            Vector2 origin = rect.position;
            Vector2 anchor = origin - visual.LayoutOffset;
            anchor.x = Mathf.Clamp(anchor.x, view.xMin, view.xMax - rect.width);
            anchor.y = Mathf.Clamp(anchor.y, view.yMin, view.yMax - rect.height);

            // 연타가 몰려도 다른 몬스터 위까지 밀리지 않도록 피격 지점 근처만 탐색한다.
            Rect nearby = Rect.MinMaxRect(
                Mathf.Max(view.xMin, anchor.x - radius),
                Mathf.Max(view.yMin, anchor.y - radius),
                Mathf.Min(view.xMax, anchor.x + rect.width + radius),
                Mathf.Min(view.yMax, anchor.y + rect.height + radius));
            rect.x = Mathf.Clamp(rect.x, nearby.xMin, nearby.xMax - rect.width);
            rect.y = Mathf.Clamp(rect.y, nearby.yMin, nearby.yMax - rect.height);

            Vector2 edge = anchor - (origin - visual.LayoutOffset);

            // 근처에 자리가 없으면 이미 표시하던 오래된 숫자만 회수한다.
            if (!TryPlace(rect, nearby, gap, out Rect placed))
            {
                ReleaseNumber(visual);
                continue;
            }

            visual.Place(placed.position - anchor, edge);
            _occupied.Add(placed);
        }
    }

    // 현재 위치와 좌우 열에서 가장 가까운 빈 영역을 탐색한다.
    private bool TryPlace(Rect start, Rect view, float gap, out Rect placed)
    {
        placed = start;
        float best = float.PositiveInfinity;

        for (int index = 0; index < 3; index++)
        {
            int column = index == 0 ? 0 : index == 1 ? -1 : 1;
            Rect candidate = start;
            candidate.x = Mathf.Clamp(
                start.x + column * (start.width + gap),
                view.xMin, view.xMax - start.width);

            for (int direction = 1; direction >= -1; direction -= 2)
            {
                candidate.y = start.y;

                // 충돌할 때마다 해당 숫자의 위 또는 아래로 한 방향씩 이동한다.
                while (candidate.yMin >= view.yMin && candidate.yMax <= view.yMax + 0.0001f)
                {
                    float distance = (candidate.position - start.position).sqrMagnitude;

                    // 이미 확보한 자리보다 멀어지는 탐색은 생략한다.
                    if (distance >= best)
                    {
                        break;
                    }

                    float next = candidate.y;
                    foreach (Rect other in _occupied)
                    {
                        // 여백까지 확보된 숫자는 이동 경로에서 제외한다.
                        if (candidate.xMax + gap <= other.xMin ||
                            candidate.xMin >= other.xMax + gap ||
                            candidate.yMax + gap <= other.yMin ||
                            candidate.yMin >= other.yMax + gap)
                        {
                            continue;
                        }

                        next = direction > 0
                            ? Mathf.Max(next, other.yMax + gap + 0.0001f)
                            : Mathf.Min(next, other.yMin - gap - candidate.height - 0.0001f);
                    }

                    // 충돌이 없는 후보를 기록하고 현재 방향의 탐색을 마친다.
                    if (next == candidate.y)
                    {
                        best = distance;
                        placed = candidate;

                        // 원위치가 비어 있으면 다른 열은 검사하지 않는다.
                        if (distance == 0f)
                        {
                            return true;
                        }

                        break;
                    }

                    candidate.y = next;
                }
            }
        }

        return !float.IsInfinity(best);
    }

    // 연출이 종료된 피해 숫자를 활성 목록에서 제거하고 반환한다.
    private void ReleaseNumber(DamageNumberVisual visual)
    {
        // 이미 반환된 피해 숫자의 중복 반환을 방지한다.
        if (!_activeNumbers.Remove(visual))
        {
            return;
        }

        _pool.Release(visual);
    }

    // 활성화된 피해 숫자를 모두 풀로 반환한다.
    private void ReleaseAllNumbers()
    {
        for (int i = _activeNumbers.Count - 1; i >= 0; i--)
        {
            DamageNumberVisual visual = _activeNumbers[i];

            _activeNumbers.RemoveAt(i);

            // 씬 종료 중 이미 제거된 숫자는 반환하지 않는다.
            if (visual != null)
            {
                _pool.Release(visual);
            }
        }
    }

    // 치명타를 우선하고 나머지 타격은 상성에 맞는 스타일을 반환한다.
    private DamageNumberStyle GetStyle(DamageResult? result)
    {
        // 별도의 공격 판정 정보가 없으면 일반 연출을 사용한다.
        if (!result.HasValue)
        {
            return _normalStyle;
        }

        DamageResult hit = result.Value;

        // 치명타가 발생하면 상성과 관계없이 치명타 연출을 사용한다.
        if (hit.IsCritical)
        {
            return _criticalStyle;
        }

        return hit.Affinity switch
        {
            AffinityType.Weak => _weakStyle,
            AffinityType.Resist => _resistStyle,
            _ => _normalStyle
        };
    }

    // 피해 숫자와 독립적으로 추가 파티클을 재생한다.
    private void PlayParticle(
        ParticleSystem prefab,
        Vector3 position)
    {
        // 동시 재생 한도를 초과하면 추가 파티클 생성을 생략한다.
        if (prefab == null ||
            _activeParticles.Count >= _maxParticleCount)
        {
            return;
        }

        // 처음 사용하는 파티클 프리팹의 전용 풀을 생성한다.
        if (!_particlePools.TryGetValue(prefab, out var pool))
        {
            pool = CreateParticlePool(prefab);

            _particlePools.Add(prefab, pool);
        }

        ParticleSystem particle = pool.Get();

        particle.transform.position = position;
        particle.gameObject.SetActive(true);

        particle.Clear(true);
        particle.Play(true);

        _activeParticles.Add(
            new ActiveParticle(particle, pool));
    }

    // 파티클 프리팹별로 재사용할 오브젝트 풀을 구성한다.
    private ObjectPool<ParticleSystem> CreateParticlePool(
        ParticleSystem prefab)
    {
        int maxCount = Mathf.Max(1, _maxParticleCount);

        return new ObjectPool<ParticleSystem>(
            createFunc: () => CreateParticle(prefab),
            actionOnGet: null,
            actionOnRelease: ResetParticle,
            actionOnDestroy: DestroyParticle,
            collectionCheck: true,
            defaultCapacity: Mathf.Min(4, maxCount),
            maxSize: maxCount);
    }

    // 재사용이 가능한 일회성 파티클을 생성한다.
    private ParticleSystem CreateParticle(
        ParticleSystem prefab)
    {
        ParticleSystem particle = Instantiate(
            prefab,
            transform);

        particle.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem[] systems =
            particle.GetComponentsInChildren<ParticleSystem>(true);

        // 자식 파티클까지 반복 재생과 자동 제거를 방지한다.
        foreach (ParticleSystem system in systems)
        {
            ParticleSystem.MainModule main = system.main;

            main.loop = false;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;
        }

        particle.gameObject.SetActive(false);

        return particle;
    }

    // 파티클 재생 상태를 초기화하고 비활성화한다.
    private void ResetParticle(ParticleSystem particle)
    {
        particle.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);

        particle.gameObject.SetActive(false);
    }

    // 보관 한도를 초과한 파티클을 제거한다.
    private void DestroyParticle(ParticleSystem particle)
    {
        // 이미 제거된 파티클은 건너뛴다.
        if (particle != null)
        {
            Destroy(particle.gameObject);
        }
    }

    // 현재 재생 중인 추가 파티클을 모두 반환한다.
    private void ReleaseAllParticles()
    {
        for (int i = _activeParticles.Count - 1; i >= 0; i--)
        {
            ActiveParticle particle = _activeParticles[i];

            // 씬 종료 중 이미 제거된 파티클은 반환하지 않는다.
            if (particle.Instance != null)
            {
                particle.Pool.Release(particle.Instance);
            }
        }

        _activeParticles.Clear();
    }
}
