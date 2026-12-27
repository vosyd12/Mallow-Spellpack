using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Player))]
// 도메인 재로드를 꺼도 이전 플레이의 정적 상태가 다음 실행에 남지 않도록 초기화한다.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class GrassInteraction : MonoBehaviour
{
    private const int LandingCapacity = 8; // MeadowBend.hlsl의 착지 배열 크기와 일치한다.
    private static GrassInteraction _active;

    private static readonly int LandingDataId = Shader.PropertyToID("_VegetationLandingData");
    private static readonly int LandingStrengthsId = Shader.PropertyToID("_VegetationLandingStrengths");
    private static readonly int LandingCountId = Shader.PropertyToID("_VegetationLandingCount");
    private static readonly int LandingDurationId = Shader.PropertyToID("_VegetationLandingDuration");

    private static readonly int PlayerPositionId =
        Shader.PropertyToID("_VegetationPlayerPosition");    // 플레이어 월드 위치

    private static readonly int PlayerMovementId =
        Shader.PropertyToID("_VegetationPlayerMovement");    // 플레이어 이동 방향과 강도

    private static readonly int WindPulseDataId =
        Shader.PropertyToID("_VegetationWindPulse");         // 돌풍 위치 및 진행 정보

    private static readonly int CutoutActiveId =
        Shader.PropertyToID("_VegetationCutoutActive");      // 나무 가림 효과 활성 상태

    private static readonly int TrailPositionsId =
        Shader.PropertyToID("_VegetationTrailPositions");    // 이동 흔적 위치 목록

    private static readonly int TrailMovementsId =
        Shader.PropertyToID("_VegetationTrailMovements");    // 이동 흔적 방향 목록

    private static readonly int TrailCountId =
        Shader.PropertyToID("_VegetationTrailCount");        // 기록된 이동 흔적 수량

    private static readonly int TrailDurationId =
        Shader.PropertyToID("_VegetationTrailDuration");     // 이동 흔적 유지 시간

    [Header("플레이어 상호작용")]
    [SerializeField, Min(0.01f)]
    private float _interactionRadius = 0.8f;

    [SerializeField, Min(0.01f)]
    private float _fullBendSpeed = 3f;

    [SerializeField, Min(0.01f)]
    private float _movementResponse = 15f;

    [Header("돌풍 연출")]
    [SerializeField, Min(0.01f)]
    private float _windPulseDuration = 0.6f;


    [Header("플레이어 이동 흔적")]
    [SerializeField, Min(0.01f)]
    private float _trailDuration = 0.45f;       // 이동 흔적 유지 시간

    [SerializeField, Min(0.01f)]
    private float _trailInterval = 0.05f;       // 이동 위치 기록 주기

    [SerializeField, Min(0f)]
    private float _trailMinDistance = 0.05f;    // 이동 흔적 최소 기록 거리

    [Header("슬라임 착지 반응")]
    [SerializeField]
    private Vector3 _landingRadii = new(0.65f, 0.95f, 1.3f); // 소형·중형·대형의 월드 반경

    [SerializeField, Min(0.01f)]
    private float _landingDuration = 0.5f; // 풀 복원 시간(초)

    private static readonly int PlayerRadiusId =
        Shader.PropertyToID("_VegetationPlayerRadius");

    private Player _player;
    private WindPulseSkill _windPulseSkill;

    private Vector2 _previousPosition;
    private Vector2 _movementVelocity;

    private Vector2 _windPulseOrigin;
    private float _windPulseRadius;
    private float _windPulseStartTime;

    private const int MaxTrailCount = 10;       // 최대 이동 흔적 기록 수량

    private readonly Vector4[] _trailPositions =
        new Vector4[MaxTrailCount];             // 이동 위치 및 기록 시간

    private readonly Vector4[] _trailMovements =
        new Vector4[MaxTrailCount];             // 이동 방향 및 강도

    private Vector2 _lastTrailPosition;         // 마지막 이동 흔적 위치

    private float _nextTrailTime;               // 다음 이동 흔적 기록 시간

    private int _trailIndex;                    // 다음 기록 배열 인덱스

    private int _trailCount;                    // 현재 기록된 이동 흔적 수량

    private readonly Vector4[] _landingData = new Vector4[LandingCapacity];
    private readonly float[] _landingStrengths = new float[LandingCapacity];
    private int _landingIndex;
    private int _landingCount;
    private float _landingEndsAt;
    private Camera _view; // 착지 기록이 가득 차면 가시 범위를 판정할 전투 카메라

    // 플레이어와 동일한 오브젝트에 있는 스킬을 가져온다.
    private void Awake()
    {
        _player = GetComponent<Player>();
        _windPulseSkill = GetComponent<WindPulseSkill>();
    }

    // 식생 반응에 필요한 이벤트를 등록하고 초기 상태를 설정한다.
    private void OnEnable()
    {
        _active = this;
        _player.Revived += ResetInteraction;
        _player.Died += ResetInteraction;

        // 바람 스킬이 연결된 경우에만 돌풍 이벤트를 구독한다.
        if (_windPulseSkill != null)
        {
            _windPulseSkill.WindPulseCast += HandleWindPulse;
        }

        ResetInteraction();
    }

    // 이벤트 구독을 해제하고 셰이더에 남은 데이터를 정리한다.
    private void OnDisable()
    {
        if (_active == this)
        {
            _active = null;
        }

        _player.Revived -= ResetInteraction;
        _player.Died -= ResetInteraction;

        // 등록했던 돌풍 이벤트를 해제한다.
        if (_windPulseSkill != null)
        {
            _windPulseSkill.WindPulseCast -= HandleWindPulse;
        }

        ResetInteraction();
    }

    // 플레이어의 이동 상태와 나무 가림 효과를 갱신한다.
    private void LateUpdate()
    {
        // 일시정지 중에는 현재 식생 반응을 유지한다.
        if (Time.deltaTime <= 0f)
        {
            return;
        }

        // 사망 시 ResetInteraction에서 초기화한 상태를 유지한다.
        if (_player.IsDead)
        {
            return;
        }

        // 전투 대기 중에는 위치 정보를 유지하고 이동 반응만 제거한다.
        if (!_player.CanAct)
        {
            _previousPosition = transform.position;
            _movementVelocity = Vector2.zero;

            Shader.SetGlobalVector(PlayerPositionId, _previousPosition);
            Shader.SetGlobalVector(PlayerMovementId, Vector2.zero);
        }
        else
        {
            UpdatePlayerInteraction();
        }

        // 정지 상태에서도 나무 가림 효과를 유지한다.
        Shader.SetGlobalFloat(CutoutActiveId, 1f);

        UpdateWindPulse();

        // 마지막 착지까지 복원되면 셰이더에서 착지 배열 순회를 생략한다.
        if (_landingCount > 0 && Time.time >= _landingEndsAt)
        {
            ResetLandings();
        }
    }

    // 일반 이동과 공격 착지 모두 현재 전투의 식생에 전달한다.
    public static void ReportLanding(Vector2 position, EnemySize size, bool attack)
    {
        if (_active == null || _active._player.IsDead)
        {
            return;
        }

        _active.RecordLanding(position, size, attack);
    }

    // position은 월드 착지점, size는 반경 기준이며 attack은 공격 착지 여부다.
    private void RecordLanding(Vector2 position, EnemySize size, bool attack)
    {
        float radius = size switch // 크기별 식생 반응 반경(월드 단위)
        {
            EnemySize.Small => _landingRadii.x,
            EnemySize.Large => _landingRadii.z,
            _ => _landingRadii.y
        };

        float landedAt = Time.time; // 풀 복원 시간을 계산할 게임 시각

        // 화면 밖의 연속 착지가 아직 보이는 풀 반응을 밀어내지 않게 한다.
        if (_landingCount == LandingCapacity && landedAt < _landingEndsAt)
        {
            if (_view == null)
            {
                _view = Camera.main;
            }

            Vector4 previous = _landingData[_landingIndex]; // 다음에 덮어쓸 착지 기록
            if (_view != null && _view.orthographic && landedAt - previous.z < _landingDuration &&
                !TouchesView(position, radius) && TouchesView(previous, previous.w))
            {
                return;
            }
        }

        // XY는 착지 위치, Z는 착지 시각, W는 반응 반경이다.
        _landingData[_landingIndex] = new Vector4(position.x, position.y, landedAt, Mathf.Max(0.01f, radius));
        _landingStrengths[_landingIndex] = attack ? 0.68f : 0.48f;

        _landingIndex = (_landingIndex + 1) % LandingCapacity;
        _landingCount = Mathf.Min(_landingCount + 1, LandingCapacity);
        _landingEndsAt = landedAt + _landingDuration;

        Shader.SetGlobalVectorArray(LandingDataId, _landingData);
        Shader.SetGlobalFloatArray(LandingStrengthsId, _landingStrengths);
        Shader.SetGlobalFloat(LandingCountId, _landingCount);
        Shader.SetGlobalFloat(LandingDurationId, _landingDuration);
    }

    // position에서 반경 radius 이내의 풀이 직교 카메라의 가장자리에 걸리는 경우도 포함한다.
    private bool TouchesView(Vector2 position, float radius)
    {
        Vector2 offset = position - (Vector2)_view.transform.position; // 카메라 중심에서 착지점까지의 변위
        float halfHeight = _view.orthographicSize; // 화면에 보이는 월드 높이의 절반
        return Mathf.Abs(offset.x) <= halfHeight * _view.aspect + radius &&
            Mathf.Abs(offset.y) <= halfHeight + radius;
    }

    // 실제 이동 거리를 이용해 플레이어의 이동 방향과 강도를 계산한다.
    private void UpdatePlayerInteraction()
    {
        Vector2 currentPosition = transform.position;

        Vector2 velocity =
            (currentPosition - _previousPosition) / Time.deltaTime;

        _previousPosition = currentPosition;

        // 물리 이동과 렌더링 프레임 차이로 인한 떨림을 완화한다.
        float response =
            1f - Mathf.Exp(-_movementResponse * Time.deltaTime);

        _movementVelocity = Vector2.Lerp(
            _movementVelocity,
            velocity,
            response);

        // 이동 속도에 따라 식생 반응 강도를 최대 1까지 제한한다.
        Vector2 movement = Vector2.ClampMagnitude(
            _movementVelocity / _fullBendSpeed,
            1f);


        // 플레이어 위치와 이동 방향을 각각 셰이더에 전달한다.
        Shader.SetGlobalVector(PlayerPositionId, currentPosition);
        Shader.SetGlobalVector(PlayerMovementId, movement);

        // 플레이어가 지나간 위치와 이동 방향을 기록한다.
        RecordMovementTrail(currentPosition, movement);

        // 반응 반경의 제곱 역수를 전달해 셰이더의 거리 계산에 사용한다.
        float inverseRadiusSquared =
            1f / (_interactionRadius * _interactionRadius);

        Shader.SetGlobalFloat(
            PlayerRadiusId,
            inverseRadiusSquared);
    }

    // 플레이어가 지나간 위치와 이동 방향을 순환 버퍼에 기록한다.
    private void RecordMovementTrail(
        Vector2 position,
        Vector2 movement)
    {
        // 기록 주기가 지나지 않았으면 기존 흔적을 유지한다.
        if (Time.time < _nextTrailTime)
        {
            return;
        }

        Vector2 offset = position - _lastTrailPosition;

        float minimumDistanceSquared =
            _trailMinDistance * _trailMinDistance;

        // 실제 이동 거리가 부족하거나 이동 반응이 없으면 기록하지 않는다.
        if (offset.sqrMagnitude < minimumDistanceSquared ||
            movement.sqrMagnitude < 0.0001f)
        {
            return;
        }

        // XY는 월드 위치, Z는 이동 흔적이 생성된 시간이다.
        _trailPositions[_trailIndex] = new Vector4(
            position.x,
            position.y,
            Time.time,
            0f);

        // 이동 방향과 강도를 별도 배열에 저장한다.
        _trailMovements[_trailIndex] = new Vector4(
            movement.x,
            movement.y,
            0f,
            0f);

        // 마지막 인덱스에 도달하면 첫 번째 위치부터 덮어쓴다.
        _trailIndex = (_trailIndex + 1) % MaxTrailCount;

        _trailCount = Mathf.Min(
            _trailCount + 1,
            MaxTrailCount);

        _lastTrailPosition = position;
        _nextTrailTime = Time.time + _trailInterval;

        UpdateTrailShader();
    }

    // 돌풍 발동 당시의 위치와 실제 스킬 반경을 저장한다.
    private void HandleWindPulse(Vector2 origin, float radius)
    {
        _windPulseOrigin = origin;
        _windPulseRadius = radius;
        _windPulseStartTime = Time.time;
    }

    // 돌풍의 진행률을 계산하여 주변 식생에 전달한다.
    private void UpdateWindPulse()
    {
        // 활성화된 돌풍이 없으면 추가 연산을 생략한다.
        if (_windPulseRadius <= 0f)
        {
            return;
        }

        float elapsed = Time.time - _windPulseStartTime;
        float progress = elapsed / _windPulseDuration;

        // 돌풍 연출이 끝나면 셰이더의 반응을 제거한다.
        if (progress >= 1f)
        {
            _windPulseRadius = 0f;

            Shader.SetGlobalVector(
                WindPulseDataId,
                Vector4.zero);

            return;
        }

        // XY는 발동 위치, Z는 최대 반경, W는 진행률이다.
        Vector4 windPulseData = new Vector4(
            _windPulseOrigin.x,
            _windPulseOrigin.y,
            _windPulseRadius,
            progress);

        Shader.SetGlobalVector(
            WindPulseDataId,
            windPulseData);
    }

    // 사망과 부활 또는 비활성화 시 식생과 가림 효과를 초기화한다.
    private void ResetInteraction()
    {
        _previousPosition = transform.position;
        _movementVelocity = Vector2.zero;

        _windPulseOrigin = Vector2.zero;
        _windPulseRadius = 0f;
        _windPulseStartTime = 0f;

        Shader.SetGlobalVector(PlayerPositionId, Vector2.zero);
        Shader.SetGlobalVector(PlayerMovementId, Vector2.zero);
        Shader.SetGlobalVector(WindPulseDataId, Vector4.zero);

        Shader.SetGlobalFloat(PlayerRadiusId, 0f);
        Shader.SetGlobalFloat(CutoutActiveId, 0f);

        ResetMovementTrail();
        ResetLandings();
    }

    // 사망·부활이나 반응 종료 후 이전 착지가 다시 사용되지 않게 한다.
    private void ResetLandings()
    {
        _landingIndex = 0;
        _landingCount = 0;
        _landingEndsAt = 0f;
        Shader.SetGlobalFloat(LandingCountId, 0f);
    }

    // 기록된 이동 흔적을 식생 셰이더에 전달한다.
    private void UpdateTrailShader()
    {
        Shader.SetGlobalVectorArray(
            TrailPositionsId,
            _trailPositions);

        Shader.SetGlobalVectorArray(
            TrailMovementsId,
            _trailMovements);

        Shader.SetGlobalInt(
            TrailCountId,
            _trailCount);

        Shader.SetGlobalFloat(
            TrailDurationId,
            _trailDuration);
    }


    // 이전 이동 흔적을 제거하고 다음 기록 위치를 초기화한다.
    private void ResetMovementTrail()
    {
        _trailIndex = 0;
        _trailCount = 0;
        _nextTrailTime = 0f;

        _lastTrailPosition = transform.position;

        // 이전 배열 데이터가 셰이더에서 사용되지 않도록 수량을 초기화한다.
        Shader.SetGlobalInt(TrailCountId, 0);
    }
}
