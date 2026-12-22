using System;
using UnityEngine;

// 경험치 구슬 한 개의 이동, 수명과 획득을 관리한다.
public class ExperienceOrb : MonoBehaviour
{
    public enum OrbState
    {
        Inactive,           // 비활성화 및 풀 대기
        Spawning,           // 생성 후 확산 이동
        Idle,               // 플레이어 접근 대기
        Attracting,         // 플레이어 방향으로 흡수 이동
        Collected           // 경험치 획득 처리 완료
    }

    [Header("시각 효과")]
    [SerializeField]
    private ExperienceOrbVisual _visual;

    [Header("생성 이동 설정")]
    [SerializeField, Min(0f)]
    private float _minSpreadDistance = 0.15f;  // 최소 확산 거리

    [SerializeField, Min(0f)]
    private float _maxSpreadDistance = 0.45f;  // 최대 확산 거리

    [SerializeField, Min(0.01f)]
    private float _spawnDuration = 0.35f;      // 생성 이동 시간(초)

    [Header("경험치 흡수 설정")]
    [SerializeField, Min(0f)]
    private float _attractionRadius = 2.5f;    // 플레이어 중심 흡수 반경

    [SerializeField, Min(0f)]
    private float _initialSpeed = 5f;          // 초기 흡수 속도(Unit/s)

    [SerializeField, Min(0.01f)]
    private float _maxSpeed = 15f;             // 최대 흡수 속도(Unit/s)

    [SerializeField, Min(0f)]
    private float _acceleration = 30f;         // 흡수 가속도(Unit/s²)

    [SerializeField, Min(0.01f)]
    private float _collectDistance = 0.2f;     // 경험치 획득 판정 거리

    [SerializeField, Min(0f)]
    private float _curveStrength = 0.25f;      // 흡수 곡선의 최대 측면 이동량

    private Player _player;
    private Action<ExperienceOrb> _releaseCallback;

    private int _experience;

    private float _lifetime;
    private float _elapsedTime;
    private float _spawnElapsedTime;
    private float _currentSpeed;

    private Vector3 _spawnPosition;
    private Vector3 _spreadPosition;

    private Vector3 _attractionStartPosition;
    private Vector3 _curveOffset;

    private float _attractionRadiusSquared;
    private float _attractionDistance;
    private float _attractionTravelled;

    public ExperienceOrbVisual Visual => _visual;

    public bool WasCollected { get; private set; }

    public OrbState State { get; private set; }

    public bool IsAttracting => State == OrbState.Attracting;

    public bool IsActive =>
        State == OrbState.Spawning ||
        State == OrbState.Idle ||
        State == OrbState.Attracting;

    public float RemainingLifetime =>
        Mathf.Max(0f, _lifetime - _elapsedTime);

    public float SpawnProgress =>
        Mathf.Clamp01(_spawnElapsedTime / _spawnDuration);

    // 풀에서 꺼낸 구슬에 새로운 경험치와 생성 정보를 설정한다.
    public void Initialize(
        Player player,
        Vector3 position,
        int experience,
        float lifetime,
        Action<ExperienceOrb> releaseCallback)
    {
        // 유효하지 않은 초기화 요청으로 구슬이 활성화되는 것을 방지한다.
        if (player == null ||
            experience <= 0 ||
            lifetime <= 0f ||
            releaseCallback == null)
        {
            throw new ArgumentException(
                "경험치 구슬 초기화 정보를 확인하세요.");
        }

        _player = player;
        _experience = experience;
        // 풀에서 재사용할 때마다 원래 반경에 이번 판의 장착 보너스를 적용한다.
        float radius = _attractionRadius * (1f + player.PlayerState.PickupRadiusBonus);
        _attractionRadiusSquared = radius * radius;
        _lifetime = lifetime;
        _releaseCallback = releaseCallback;

        _elapsedTime = 0f;
        _spawnElapsedTime = 0f;
        _currentSpeed = 0f;

        WasCollected = false;

        _attractionDistance = 0f;
        _attractionTravelled = 0f;
        _curveOffset = Vector3.zero;

        _spawnPosition = position;
        _spreadPosition = CalculateSpreadPosition(position);

        transform.position = position;

        State = OrbState.Spawning;

        gameObject.SetActive(true);
    }

    // 구슬의 생존 상태와 현재 동작에 따라 이동 및 수집을 처리한다.
    private void Update()
    {
        // 비활성 구슬과 획득 처리가 완료된 구슬은 갱신하지 않는다.
        if (!IsActive)
        {
            return;
        }

        // 플레이어가 사라지거나 사망하면 경험치 없이 구슬을 반환한다.
        if (_player == null || _player.IsDead)
        {
            Release();
            return;
        }

        // 카드 선택과 일시정지 중에는 수명과 이동을 유지한다.
        if (_player.IsLevelUpCardOpen || Time.deltaTime <= 0f)
        {
            return;
        }

        float deltaTime = Time.deltaTime;

        // 흡수 상태로 전환되더라도 생성 연출 진행 시간은 유지한다.
        _spawnElapsedTime = Mathf.Min(
            _spawnElapsedTime + deltaTime,
            _spawnDuration);

        // 흡수가 시작된 구슬은 수명과 관계없이 플레이어를 추적한다.
        if (IsAttracting)
        {
            UpdateAttraction(deltaTime);
            return;
        }

        // 생성 연출 도중에도 흡수 범위에 들어오면 즉시 추적을 시작한다.
        if (IsWithinAttractionRadius())
        {
            BeginAttraction();
            UpdateAttraction(deltaTime);
            return;
        }

        _elapsedTime += deltaTime;

        // 수집되지 않은 구슬은 수명이 끝나면 보상 없이 반환한다.
        if (_elapsedTime >= _lifetime)
        {
            Release();
            return;
        }

        // 생성 상태에서는 최초 위치에서 확산 지점까지 이동한다.
        if (State == OrbState.Spawning)
        {
            UpdateSpawning();
        }
    }

    // 몬스터 사망 위치를 기준으로 무작위 확산 지점을 계산한다.
    private Vector3 CalculateSpreadPosition(Vector3 origin)
    {
        Vector2 direction =
            UnityEngine.Random.insideUnitCircle.normalized;

        float distance = UnityEngine.Random.Range(
            _minSpreadDistance,
            Mathf.Max(_minSpreadDistance, _maxSpreadDistance));

        return origin + (Vector3)(direction * distance);
    }

    // 생성 직후 확산 지점까지 이동하고 완료되면 대기 상태로 전환한다.
    private void UpdateSpawning()
    {
        float progress = SpawnProgress;

        float easedProgress =
            1f - (1f - progress) * (1f - progress);

        transform.position = Vector3.Lerp(
            _spawnPosition,
            _spreadPosition,
            easedProgress);

        // 확산 이동이 끝난 구슬은 현재 위치에서 흡수를 기다린다.
        if (progress >= 1f)
        {
            State = OrbState.Idle;
        }
    }

    // 플레이어와 구슬의 지면상 거리가 흡수 반경 안인지 확인한다.
    private bool IsWithinAttractionRadius()
    {
        Vector2 difference =
            _player.transform.position - transform.position;

        return difference.sqrMagnitude <= _attractionRadiusSquared;
    }

    // 현재 위치를 기준으로 흡수 이동과 곡선 방향을 초기화한다.
    private void BeginAttraction()
    {
        State = OrbState.Attracting;

        _currentSpeed = Mathf.Min(_initialSpeed, _maxSpeed);
        _attractionStartPosition = transform.position;
        _attractionTravelled = 0f;

        Vector2 direction =
            _player.transform.position - _attractionStartPosition;

        _attractionDistance = direction.magnitude;

        // 플레이어 방향에 수직인 축으로 곡선의 좌우 방향을 결정한다.
        Vector2 perpendicular =
            new Vector2(-direction.y, direction.x).normalized;

        float curveDirection =
            UnityEngine.Random.value < 0.5f ? -1f : 1f;

        float curveAmount = Mathf.Min(
            _curveStrength,
            _attractionDistance * 0.25f);

        _curveOffset =
            (Vector3)(perpendicular * curveDirection * curveAmount);
    }

    // 플레이어의 현재 위치를 추적하며 가속 이동과 곡선 궤적을 계산한다.
    private void UpdateAttraction(float deltaTime)
    {
        Vector3 targetPosition = _player.transform.position;
        targetPosition.z = _attractionStartPosition.z;

        Vector2 difference = targetPosition - transform.position;

        // 이미 획득 범위에 도달한 구슬은 추가 이동 없이 지급한다.
        if (difference.sqrMagnitude <=
            _collectDistance * _collectDistance)
        {
            Collect();
            return;
        }

        _currentSpeed = Mathf.MoveTowards(
            _currentSpeed,
            _maxSpeed,
            _acceleration * deltaTime);

        _attractionTravelled += _currentSpeed * deltaTime;

        float progress = Mathf.Clamp01(
            _attractionTravelled /
            Mathf.Max(0.001f, _attractionDistance));

        // 시작점과 도착점에서는 측면 이동량이 0이 되도록 계산한다.
        // 흡수 곡선 처리
        float curve = 4f * progress * (1f - progress);

        Vector3 position = Vector3.Lerp(
            _attractionStartPosition,
            targetPosition,
            progress);

        transform.position = position + _curveOffset * curve;

        // 이동 중 목표에 도달한 경우 같은 프레임에 경험치를 지급한다.
        Vector2 remaining = targetPosition - transform.position;

        if (progress >= 1f ||
            remaining.sqrMagnitude <=
            _collectDistance * _collectDistance)
        {
            Collect();
        }
    }

    // 구슬의 획득 상태를 기록하고 경험치를 한 번만 지급한다.
    private void Collect()
    {
        // 흡수 중인 구슬만 획득할 수 있다.
        if (!IsAttracting)
        {
            return;
        }

        State = OrbState.Collected;
        WasCollected = true;

        _player.GainExperience(_experience);

        // 획득 연출과 실제 풀 반환 시점은 생성기에서 관리한다.
        Release();
    }

    // 만료 및 획득 완료된 구슬을 생성기에 반환한다.
    public void Release()
    {
        // 이미 반환된 구슬의 중복 반환을 방지한다.
        if (State == OrbState.Inactive)
        {
            return;
        }

        State = OrbState.Inactive;

        Action<ExperienceOrb> callback = _releaseCallback;

        _releaseCallback = null;
        _player = null;
        _experience = 0;

        callback?.Invoke(this);
    }
}