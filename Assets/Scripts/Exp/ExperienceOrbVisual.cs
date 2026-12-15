using UnityEngine;

// 경험치 구슬의 생성, 대기, 흡수와 획득 연출을 관리한다.
public class ExperienceOrbVisual : MonoBehaviour
{
    [Header("구슬 참조")]
    [SerializeField]
    private ExperienceOrb _orb;

    [SerializeField]
    private Transform _core;

    [SerializeField]
    private Renderer _coreRenderer;

    [Header("시각 효과")]
    [SerializeField]
    private TrailRenderer _trail;

    [SerializeField]
    private ParticleSystem _flightMotes;

    [SerializeField]
    private ParticleSystem _pickupSparks;

    [SerializeField]
    private ParticleSystem _pickupPulse;

    [Header("몬스터 크기별 구슬 배율")]
    [SerializeField, Min(0.01f)]
    private float _smallScale = 1f;         // 소형 몬스터 구슬 배율

    [SerializeField, Min(0.01f)]
    private float _mediumScale = 1.15f;     // 중형 몬스터 구슬 배율

    [SerializeField, Min(0.01f)]
    private float _largeScale = 1.3f;       // 대형 몬스터 구슬 배율

    [SerializeField, Min(0.01f)]
    private float _bossScale = 1.6f;        // 보스 몬스터 구슬 배율

    [Header("생성 연출")]
    [SerializeField, Min(0f)]
    private float _spawnHeight = 0.5f;     // 생성 시 최대 높이

    [SerializeField]
    private AnimationCurve _spawnHeightCurve = new(
        new Keyframe(0f, 0f),
        new Keyframe(0.35f, 1f),
        new Keyframe(0.8f, 0f),
        new Keyframe(0.9f, 0.16f),
        new Keyframe(1f, 0f));

    [SerializeField]
    private AnimationCurve _spawnScaleCurve = new(
        new Keyframe(0f, 0.3f),
        new Keyframe(0.35f, 1.1f),
        new Keyframe(0.8f, 0.95f),
        new Keyframe(1f, 1f));

    [Header("대기 연출")]
    [SerializeField, Min(0f)]
    private float _floatHeight = 0.05f;    // 부유 높이

    [SerializeField, Min(0.01f)]
    private float _floatDuration = 1.5f;   // 부유 반복 주기(초)

    [SerializeField]
    private AnimationCurve _floatCurve = new(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f));

    [Header("흡수 연출")]
    [SerializeField, Min(0.01f)]
    private float _attractBlendTime = 0.1f; // 흡수 전환 시간(초)

    [Header("소멸 연출")]
    [SerializeField, Min(0.01f)]
    private float _fadeDuration = 0.5f;    // 소멸 연출 시간(초)

    [SerializeField]
    private AnimationCurve _fadeCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private static readonly int OpacityId =
        Shader.PropertyToID("_Opacity");

    private MaterialPropertyBlock _propertyBlock;

    private Vector3 _originalScale;
    private Vector3 _originalLocalPosition;
    private Vector3 _attractStartPosition;

    private float _sizeMultiplier;
    private float _floatPhase;
    private float _attractElapsed;
    private float _attractStartScale;
    private float _currentScale;

    private bool _isAttracting;
    private bool _isCollected;

    public bool IsCollected => _isCollected;

    // 프리팹의 기본 크기와 위치를 보관하고 개별 렌더링 설정을 준비한다.
    private void Awake()
    {
        _originalScale = _core.localScale;
        _originalLocalPosition = transform.localPosition;

        _propertyBlock = new MaterialPropertyBlock();
    }

    // 게임 로직의 위치와 상태가 갱신된 뒤 시각 효과를 반영한다.
    private void LateUpdate()
    {
        // 획득 완료 또는 비활성 구슬은 본체 연출을 갱신하지 않는다.
        if (_isCollected || _orb == null || !_orb.IsActive)
        {
            return;
        }

        // 일시정지 중에는 시각적 이동도 정지한다.
        if (Time.deltaTime <= 0f)
        {
            return;
        }

        switch (_orb.State)
        {
            case ExperienceOrb.OrbState.Spawning:
                UpdateSpawnVisual();
                break;

            case ExperienceOrb.OrbState.Idle:
                UpdateIdleVisual();
                break;

            case ExperienceOrb.OrbState.Attracting:
                UpdateAttractionVisual();
                break;
        }
    }

    // 풀에서 재사용할 구슬의 크기와 시각 효과를 초기화한다.
    public void Initialize(EnemySize size, bool isBoss)
    {
        _isAttracting = false;
        _isCollected = false;

        _attractElapsed = 0f;
        _floatPhase = Random.value;

        _sizeMultiplier = GetSizeMultiplier(size, isBoss);

        transform.localPosition = _originalLocalPosition;

        _core.gameObject.SetActive(true);

        SetScale(_spawnScaleCurve.Evaluate(0f));
        SetOpacity(1f);

        ResetEffects();
    }

    // 몬스터 크기와 보스 여부에 맞는 구슬 크기 배율을 반환한다.
    private float GetSizeMultiplier(EnemySize size, bool isBoss)
    {
        // 보스는 일반 몬스터의 크기보다 보스 전용 설정을 우선한다.
        if (isBoss)
        {
            return _bossScale;
        }

        return size switch
        {
            EnemySize.Small => _smallScale,
            EnemySize.Medium => _mediumScale,
            EnemySize.Large => _largeScale,
            _ => _smallScale
        };
    }

    // 생성 진행도에 따라 포물선 높이와 크기 변화를 적용한다.
    private void UpdateSpawnVisual()
    {
        float progress = _orb.SpawnProgress;

        float height =
            _spawnHeightCurve.Evaluate(progress) * _spawnHeight;

        transform.localPosition =
            _originalLocalPosition + Vector3.up * height;

        SetScale(_spawnScaleCurve.Evaluate(progress));
    }

    // 대기 중에는 미세하게 부유하고 수명 만료 직전에 소멸 연출을 적용한다.
    private void UpdateIdleVisual()
    {
        float phase = Mathf.Repeat(
            Time.time / _floatDuration + _floatPhase,
            1f);

        float height =
            _floatCurve.Evaluate(phase) * _floatHeight;

        transform.localPosition =
            _originalLocalPosition + Vector3.up * height;

        // 남은 수명이 소멸 연출 구간에 들어오면 크기와 투명도를 감소시킨다.
        if (_orb.RemainingLifetime <= _fadeDuration)
        {
            float progress = Mathf.Clamp01(
                _orb.RemainingLifetime / _fadeDuration);

            float amount = _fadeCurve.Evaluate(progress);

            SetScale(amount);
            SetOpacity(amount);
        }
    }

    // 흡수 이동 중 생성 연출을 이어가고 구슬의 시각적 높이를 정리한다.
    private void UpdateAttractionVisual()
    {
        // 최초 흡수 진입 시 이동 잔상과 파티클을 시작한다.
        if (!_isAttracting)
        {
            BeginAttractionVisual();
        }

        // 생성 연출이 남아 있으면 흡수 이동과 동시에 재생한다.
        if (_orb.SpawnProgress < 1f)
        {
            UpdateSpawnVisual();

            _attractStartPosition = transform.localPosition;
            _attractStartScale = _currentScale;

            return;
        }

        _attractElapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(
            _attractElapsed / _attractBlendTime);

        transform.localPosition = Vector3.Lerp(
            _attractStartPosition,
            _originalLocalPosition,
            progress);

        SetScale(Mathf.Lerp(
            _attractStartScale,
            1f,
            progress));
    }

    // 이동 잔상과 흡수 파티클을 시작하고 소멸 중이던 구슬의 밝기를 복구한다.
    private void BeginAttractionVisual()
    {
        _isAttracting = true;
        _attractElapsed = 0f;

        _attractStartPosition = transform.localPosition;
        _attractStartScale = _currentScale;

        SetOpacity(1f);

        // 이전 풀 사용 시 남아 있던 궤적을 제거한 후 잔상을 생성한다.
        if (_trail != null)
        {
            _trail.Clear();
            _trail.emitting = true;
        }

        // 흡수 이동 중 재생할 입자가 연결된 경우에만 시작한다.
        if (_flightMotes != null)
        {
            _flightMotes.Play();
        }
    }

    // 구슬 본체를 숨기고 기존 잔상과 획득 파티클을 유지한다.
    public void PlayCollection(bool playPickupEffects)
    {
        // 동일한 구슬의 획득 연출이 중복 재생되는 것을 방지한다.
        if (_isCollected)
        {
            return;
        }

        _isCollected = true;

        _core.gameObject.SetActive(false);

        // 기존 잔상 생성을 먼저 중단한 후 획득 효과의 위치를 맞춘다.
        if (_trail != null)
        {
            _trail.emitting = false;
        }

        transform.localPosition = _originalLocalPosition;

        // 이동 입자는 현재 생성된 입자의 수명만큼 유지한다.
        if (_flightMotes != null)
        {
            _flightMotes.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting);
        }

        // 동시 획득 제한에 걸린 경우 추가 발광과 입자 방출을 생략한다.
        if (!playPickupEffects)
        {
            return;
        }

        // 획득 지점에서 작은 빛 입자를 방출한다.
        if (_pickupSparks != null)
        {
            _pickupSparks.Play();
        }

        // 획득 지점에 짧은 발광 효과를 재생한다.
        if (_pickupPulse != null)
        {
            _pickupPulse.Play();
        }
    }

    // 구슬 획득 후 남아 있는 잔상과 파티클의 재생 여부를 확인한다.
    public bool HasRemainingEffects()
    {
        return (_trail != null && _trail.positionCount > 0) ||
               (_flightMotes != null && _flightMotes.IsAlive(true)) ||
               (_pickupSparks != null && _pickupSparks.IsAlive(true)) ||
               (_pickupPulse != null && _pickupPulse.IsAlive(true));
    }

    // 구슬의 기본 크기와 몬스터별 배율에 연출 배율을 적용한다.
    private void SetScale(float scale)
    {
        _currentScale = scale;

        _core.localScale =
            _originalScale * (_sizeMultiplier * scale);
    }

    // 공유 머터리얼을 복제하지 않고 해당 구슬의 투명도만 변경한다.
    private void SetOpacity(float opacity)
    {
        _coreRenderer.GetPropertyBlock(_propertyBlock);

        _propertyBlock.SetFloat(
            OpacityId,
            Mathf.Clamp01(opacity));

        _coreRenderer.SetPropertyBlock(_propertyBlock);
    }

    // 구슬 재사용 시 기존 잔상과 파티클을 모두 제거한다.
    public void ResetEffects()
    {
        // 이전 위치에서 새로운 위치까지 잔상이 이어지는 것을 방지한다.
        if (_trail != null)
        {
            _trail.emitting = false;
            _trail.Clear();
        }

        StopAndClear(_flightMotes);
        StopAndClear(_pickupSparks);
        StopAndClear(_pickupPulse);
    }

    // 파티클의 재생을 중단하고 남아 있는 입자를 제거한다.
    private void StopAndClear(ParticleSystem effect)
    {
        // 연결되지 않은 선택적 효과는 초기화 대상에서 제외한다.
        if (effect == null)
        {
            return;
        }

        effect.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}