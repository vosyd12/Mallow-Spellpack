using UnityEngine;

// 치명타 피격 시 슬라임 몸체의 반동과 탄성 변형을 관리한다.
[DisallowMultipleComponent]
[RequireComponent(typeof(Enemy))]
public class SlimeHitMotion : MonoBehaviour
{
    [Header("피격 모션 대상")]
    [SerializeField]
    private Transform _motionRoot;

    [Header("피격 모션 설정")]
    [SerializeField, Min(0.01f)]
    private float _duration = 0.28f;          // 피격 모션 지속 시간(초)

    [SerializeField, Min(0f)]
    private float _playInterval = 0.08f;      // 최소 재생 간격(초)

    [SerializeField, Min(0f)]
    private float _recoilDistance = 0.18f;    // 피격 반동 거리(Unit)

    [SerializeField, Range(0f, 45f)]
    private float _rotationAngle = 14f;       // 최대 회전 각도(도)

    [Header("몸체 변형 설정")]
    [SerializeField, Range(0f, 1f)]
    private float _stretchAmount = 0.25f;     // 가로 확장 비율

    [SerializeField, Range(0f, 0.9f)]
    private float _squashAmount = 0.22f;      // 세로 압축 비율

    [Header("보스 피격 설정")]
    [SerializeField, Range(0f, 1f)]
    private float _bossMotionScale = 0.5f;    // 보스 변형 강도 배율

    [SerializeField, Min(0f)]
    private float _bossRecoilDistance = 0.07f; // 보스 반동 거리(Unit)

    [Header("피격 반동 곡선")]
    [SerializeField]
    private AnimationCurve _recoilCurve = new(
        new Keyframe(0f, 0f),
        new Keyframe(0.15f, 1f),
        new Keyframe(0.45f, -0.25f),
        new Keyframe(0.7f, 0.1f),
        new Keyframe(1f, 0f));

    [Header("몸체 변형 곡선")]
    [SerializeField]
    private AnimationCurve _scaleCurve = new(
        new Keyframe(0f, 0f),
        new Keyframe(0.12f, 1f),
        new Keyframe(0.35f, -0.55f),
        new Keyframe(0.6f, 0.25f),
        new Keyframe(1f, 0f));

    [Header("회전 곡선")]
    [SerializeField]
    private AnimationCurve _rotationCurve = new(
        new Keyframe(0f, 0f),
        new Keyframe(0.15f, 1f),
        new Keyframe(0.4f, -0.45f),
        new Keyframe(0.7f, 0.15f),
        new Keyframe(1f, 0f));

    private Enemy _enemy;

    private Vector3 _defaultPosition;
    private Vector3 _defaultScale;
    private Quaternion _defaultRotation;

    private Vector3 _recoilOffset;

    private float _elapsedTime;
    private float _nextPlayTime;
    private float _motionScale;
    private float _rotationDirection;

    private bool _isPlaying;

    // 피격 모션 대상의 초기 위치와 크기 및 회전을 저장한다.
    private void Awake()
    {
        _enemy = GetComponent<Enemy>();

        // 몬스터 루트나 외부 오브젝트의 변형을 방지한다.
        if (_motionRoot == null ||
            _motionRoot == transform ||
            !_motionRoot.IsChildOf(transform))
        {
            Debug.LogError(
                "피격 모션 전용 자식 Transform을 연결해주세요.",
                this);

            enabled = false;
            return;
        }

        _defaultPosition = _motionRoot.localPosition;
        _defaultScale = _motionRoot.localScale;
        _defaultRotation = _motionRoot.localRotation;
    }

    // 활성화 시 사망 이벤트를 연결하고 재생 제한을 초기화한다.
    private void OnEnable()
    {
        _nextPlayTime = 0f;

        _enemy.Died += ResetMotion;
    }

    // 비활성화 시 이벤트를 해제하고 몸체를 초기 상태로 복원한다.
    private void OnDisable()
    {
        // 초기 참조가 준비된 경우에만 이벤트를 해제한다.
        if (_enemy != null)
        {
            _enemy.Died -= ResetMotion;
        }

        ResetMotion();
    }

    // 치명타 피격 방향과 보스 여부에 따라 반동 모션을 시작한다.
    public void Play(
        Vector2 hitDirection,
        bool isBoss)
    {
        // 비활성화, 사망 또는 연속 재생 제한 상태에서는 재생하지 않는다.
        if (!isActiveAndEnabled ||
            _enemy.IsDead ||
            Time.time < _nextPlayTime)
        {
            return;
        }

        _nextPlayTime = Time.time + _playInterval;

        // 이전 피격 모션의 변형이 누적되지 않도록 초기화한다.
        ResetMotion();

        // 피격 방향이 없는 공격은 위쪽으로 반동을 적용한다.
        if (hitDirection.sqrMagnitude < 0.0001f)
        {
            hitDirection = Vector2.up;
        }

        hitDirection.Normalize();

        _motionScale = isBoss
            ? _bossMotionScale
            : 1f;

        float recoilDistance = isBoss
            ? _bossRecoilDistance
            : _recoilDistance;

        // 월드 공간의 공격 방향을 몸체 부모의 로컬 공간으로 변환한다.
        _recoilOffset =
            _motionRoot.parent.InverseTransformVector(
                (Vector3)hitDirection * recoilDistance);

        _rotationDirection =
            hitDirection.x >= 0f ? -1f : 1f;

        _elapsedTime = 0f;
        _isPlaying = true;

        UpdateMotion(0f);
    }

    // 기존 슬라임 모션 처리 이후 피격 전용 몸체 변형을 갱신한다.
    private void LateUpdate()
    {
        // 피격 모션 재생 중에만 갱신한다.
        if (!_isPlaying)
        {
            return;
        }

        _elapsedTime += Time.deltaTime;

        float normalizedTime = Mathf.Clamp01(
            _elapsedTime / Mathf.Max(0.01f, _duration));

        UpdateMotion(normalizedTime);

        // 연출이 끝나면 원래 몸체 상태로 복원한다.
        if (normalizedTime >= 1f)
        {
            ResetMotion();
        }
    }

    // 진행 시간에 맞춰 위치와 크기 및 회전을 적용한다.
    private void UpdateMotion(float normalizedTime)
    {
        float recoil =
            _recoilCurve.Evaluate(normalizedTime);

        float deformation =
            _scaleCurve.Evaluate(normalizedTime);

        float rotation =
            _rotationCurve.Evaluate(normalizedTime);

        // 공격 방향에 맞춰 몸체의 시각적인 반동을 적용한다.
        _motionRoot.localPosition =
            _defaultPosition + _recoilOffset * recoil;

        // 압축과 탄성 복원에 따른 몸체 크기를 계산한다.
        float scaleX =
            1f + deformation * _stretchAmount * _motionScale;

        float scaleY =
            1f - deformation * _squashAmount * _motionScale;

        _motionRoot.localScale = Vector3.Scale(
            _defaultScale,
            new Vector3(
                Mathf.Max(0.01f, scaleX),
                Mathf.Max(0.01f, scaleY),
                1f));

        // 공격 방향에 맞춰 몸체를 기울인다.
        float angle =
            rotation *
            _rotationAngle *
            _rotationDirection *
            _motionScale;

        _motionRoot.localRotation =
            _defaultRotation *
            Quaternion.Euler(0f, 0f, angle);
    }

    // 피격 모션을 종료하고 몸체의 기본 Transform을 복원한다.
    private void ResetMotion()
    {
        // 재생 중인 모션이 없으면 기존 상태를 유지한다.
        if (!_isPlaying || _motionRoot == null)
        {
            return;
        }

        _isPlaying = false;
        _elapsedTime = 0f;

        _motionRoot.localPosition = _defaultPosition;
        _motionRoot.localScale = _defaultScale;
        _motionRoot.localRotation = _defaultRotation;
    }
}
