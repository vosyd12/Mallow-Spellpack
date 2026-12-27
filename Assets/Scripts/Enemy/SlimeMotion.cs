using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Enemy), typeof(Rigidbody2D))]
// 슬라임의 도약·착지·공격 타이밍을 물리 이동과 Animator 상태에 맞춘다.
public class SlimeMotion : MonoBehaviour, IEnemyNavigationReceiver
{
    // Attack 클립의 하강·첫 착지 키 시간과 함께 유지한다.
    private const float AttackDescentTime = 0.64f;
    private const float AttackImpactTime = 0.68f;
    private const float AnimationTimeTolerance = 0.0001f;
    private const float AttackTravelReference = 0.50f;

    private enum MotionState
    {
        Idle,
        Prepare,
        Jump,
        Land,
        Attack
    }

    private static readonly int[] AnimationStates =
    {
        Animator.StringToHash("Base Layer.Idle"),
        Animator.StringToHash("Base Layer.Prepare"),
        Animator.StringToHash("Base Layer.Jump"),
        Animator.StringToHash("Base Layer.Land"),
        Animator.StringToHash("Base Layer.Attack")
    };

    [SerializeField] 
    private Animator _animator;

    [SerializeField, Min(0.01f)]
    private float _prepareDuration = 0.15f;

    [SerializeField, Min(0.01f)]
    private float _jumpDuration = 0.3f;

    [SerializeField, Min(0.01f)]
    private float _landDuration = 0.12f;

    [SerializeField, Min(0f)]
    private float _postLandingDelay; // 일반 착지 모션이 끝난 뒤 추가 대기(초)

    [SerializeField, Min(0.01f)]
    private float _attackDuration = 0.8f;

    [SerializeField, Min(0f)]
    private float _attackRange = 1.5f;
    [SerializeField, Min(0.01f)]
    private float _attackCooldown = 2f;
    [SerializeField, Min(1f)]
    private float _attackMoveSpeedMultiplier = 4f;
    [SerializeField, Min(0f)]
    private float _attackHopHeight = 1.4f;
    [SerializeField, Range(1f, 3f)]
    private float _attackDustSpread = 1.8f;
    [SerializeField, Range(1, 3)]
    private int _attackDustCountMultiplier = 2;

    // 실제 도약 클립의 최고 높이에 맞추는 먼지 연출 기준값.
    [SerializeField, Min(0f)]
    private float _hopHeight = 0.7f;

    [SerializeField, Min(1)]
    private int _dustParticleCount = 15;

    [SerializeField]
    private Vector2 _dustOffset = new Vector2(0f, -0.15f);

    [SerializeField]
    private float _attackHitRange = 0.6f;

    [SerializeField]
    private AnimationClip _deathClip;

    // 사망 연출과 스테이지 복구에 함께 사용하는 클립 길이(초).
    internal float DeathDuration => _deathClip != null ? _deathClip.length : 0f;

    [SerializeField]
    private GameObject _groundShadow;

    [SerializeField, Min(0f)]
    private float _stopDuration = 0.5f;


    [Header("피격 정지 설정")]
    [SerializeField, Min(0f)]
    private float _hitStopDuration = 0.06f;         // 일반 피격 정지 시간(초)

    [SerializeField, Min(0f)]
    private float _criticalHitStopDuration = 0.09f; // 치명타 피격 정지 시간(초)

    [SerializeField, Min(0f)]
    private float _bossHitStopDuration = 0.07f;     // 보스 치명타 정지 시간(초)

    [SerializeField, Min(0f)]
    private float _hitStopInterval = 0.2f;          // 연속 피격 정지 제한 시간(초)

    private const float AttackLandingHold = 0.05f;

    private float _nextHitStopTime;

    private float _stopRemaining;

    private Enemy _enemy;
    private Rigidbody2D _rd;
    private IEnemyNavigation _navigation;

    private MotionState _state;
    private float _stateTime;
    private float _stateDuration;

    private Vector2 _jumpDirection;
    private float _jumpSpeed;
    private float _attackCooldownRemaining;
    private float _attackRecoveryRemaining;
    private bool _attackLanded;

    private Vector2 _knockbackVelocity;
    private float _knockbackTimeRemaining;

    private static readonly int DeathState =
        Animator.StringToHash("Base Layer.Death");

    // 각 Attack 클립에서 몸체가 지면을 떠나는 지점.
    private float AttackTakeoffTime => _enemy.EnemyState.Size switch
    {
        EnemySize.Small => 0.22f,
        EnemySize.Medium => 0.30f,
        EnemySize.Large => 0.38f,
        _ => 0.18f
    };

    // 스포너가 우회 기능을 연결한 개체에서만 이동 경로를 보정한다.
    public void SetNavigation(IEnemyNavigation navigation)
    {
        _navigation = navigation;
    }

    private void Awake()
    {
        _enemy = GetComponent<Enemy>();
        _rd = GetComponent<Rigidbody2D>();

        if (_animator == null ||
            _animator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "SlimeMotion에 Animator와 Controller를 연결해야 합니다.",
                this);

            enabled = false;
        }
    }

    private void OnEnable()
    {
        _enemy.Died += PlayDeath;

        _stopRemaining = 0f;
        _nextHitStopTime = 0f;
        ChangeState(MotionState.Idle);
        _attackCooldownRemaining = _enemy.EnemyState.IsBoss
            ? Random.Range(0f, _attackCooldown)
            : 0f;
    }

    private void OnDisable()
    {
        _knockbackTimeRemaining = 0f;

        if (_enemy != null)
        {
            _enemy.Died -= PlayDeath;
        }

        if (_rd != null)
        {
            _rd.linearVelocity = Vector2.zero;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryContactDamage(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryContactDamage(collision);
    }

    // 일반 슬라임은 플레이어와 접촉했을 때만 피해를 주고 기존 개체별 쿨다운을 사용한다.
    private void TryContactDamage(Collision2D collision)
    {
        if (!isActiveAndEnabled || !_enemy.CanAct ||
            _enemy.EnemyState.IsBoss || _attackCooldownRemaining > 0f)
        {
            return;
        }

        Transform target = _enemy.Target;
        GameObject other = collision.rigidbody != null
            ? collision.rigidbody.gameObject
            : collision.gameObject;
        if (target == null || other != target.gameObject ||
            !target.TryGetComponent<Player>(out var player) || !player.CanAct)
        {
            return;
        }

        _attackCooldownRemaining = _attackCooldown;
        player.TakeDamage(_enemy.EnemyState.Attack);
    }

    private void FixedUpdate()
    {
        if (!_enemy.CanAct)
        {
            return;
        }

        _rd.linearVelocity = Vector2.zero;
        _attackCooldownRemaining = Mathf.Max(
            0f, _attackCooldownRemaining - Time.fixedDeltaTime);

        if (_stopRemaining > 0f)
        {
            _stopRemaining = Mathf.Max(
                0f, _stopRemaining - Time.fixedDeltaTime);

            MoveWithKnockback(Vector2.zero);

            if (_stopRemaining <= 0f)
            {
                _animator.speed = 1f / _stateDuration;
            }

            return;
        }

        if (_enemy.Target == null)
        {
            if (_state != MotionState.Idle)
            {
                ChangeState(MotionState.Idle);
            }

            MoveWithKnockback(Vector2.zero);
            return;
        }

        if (_state == MotionState.Idle)
        {
            ChangeState(MotionState.Prepare);
            MoveWithKnockback(Vector2.zero);
            return;
        }

        Vector2 movement = Vector2.zero;

        if (_state == MotionState.Jump)
        {
            float moveTime = Mathf.Min(
                Time.fixedDeltaTime,
                Mathf.Max(0f, _stateDuration - _stateTime));

            movement = _jumpDirection * _jumpSpeed * moveTime;
        }
        else if (_state == MotionState.Attack)
        {
            // 압축과 착지 반동 사이의 공중 구간에서 전진한다.
            float flightStart = _stateDuration * AttackTakeoffTime;
            float flightEnd = _stateDuration * AttackImpactTime;
            if (_stateTime <= flightStart && _stateTime + Time.fixedDeltaTime > flightStart)
            {
                AnimatorStateInfo animation = _animator.GetCurrentAnimatorStateInfo(0);
                if (animation.fullPathHash != AnimationStates[(int)MotionState.Attack] ||
                    animation.normalizedTime < AttackTakeoffTime - AnimationTimeTolerance)
                {
                    _stateTime = flightStart;
                    MoveWithKnockback(Vector2.zero);
                    return;
                }

                // 보스는 실제 이륙 시점에 착지 방향을 확정한다.
                if (_enemy.EnemyState.IsBoss)
                {
                    SetAttackTrajectory();
                }
            }

            float moveTime = Mathf.Max(
                0f,
                Mathf.Min(_stateTime + Time.fixedDeltaTime, flightEnd) -
                Mathf.Max(_stateTime, flightStart));
            movement = _jumpDirection * _jumpSpeed * moveTime;
        }

        // 도약 이동과 넉백을 합쳐 물리 프레임당 한 번 이동한다.
        // 현재 물리 프레임의 최종 이동은 도약과 넉백을 합쳐 적용한다.
        MoveWithKnockback(movement);
        _stateTime += Time.fixedDeltaTime;

        if (_stateTime < _stateDuration)
        {
            return;
        }

        switch (_state)
        {
            case MotionState.Prepare:
                // 왕관 보스만 별도 공격 도약을 사용한다.
                BeginJump(_enemy.EnemyState.IsBoss && CanBeginBossAttack());
                break;

            case MotionState.Jump:
                ChangeState(MotionState.Land);
                SpawnLandingDust();
                break;

            case MotionState.Land:
                // 착지 클립을 기존 속도로 끝낸 뒤 다음 도약 준비까지 기다린다.
                if (_stateTime >= _stateDuration + _postLandingDelay)
                {
                    ChangeState(MotionState.Prepare);
                }
                break;

            case MotionState.Attack:
                AnimatorStateInfo animation = _animator.GetCurrentAnimatorStateInfo(0);
                if (_attackLanded &&
                    animation.fullPathHash == AnimationStates[(int)MotionState.Attack] &&
                    animation.normalizedTime >= 1f)
                {
                    _attackRecoveryRemaining -= Time.fixedDeltaTime;
                    if (_attackRecoveryRemaining <= 0f)
                    {
                        ChangeState(MotionState.Prepare);
                    }
                }
                break;
        }
    }

    // 호출 시점의 공격 애니메이션 상태를 animation에 담는다. 두 갱신 사이에는 캐시하지 않는다.
    private bool TryGetAttackAnimation(out AnimatorStateInfo animation)
    {
        // 정지 중이거나 이번 공격을 이미 처리했다면 애니메이터를 조회하지 않는다.
        animation = default;
        if (!CanLandAttack() || Time.deltaTime <= 0f)
        {
            return false;
        }

        animation = _animator.GetCurrentAnimatorStateInfo(0);
        return animation.fullPathHash == AnimationStates[(int)MotionState.Attack];
    }

    // 애니메이터 갱신 전의 animation을 기준으로 다음 동작 경계까지 속도를 제한한다.
    private void Update()
    {
        if (!TryGetAttackAnimation(out AnimatorStateInfo animation))
        {
            return;
        }

        // 한 프레임이 길어도 이륙, 하강, 첫 착지 자세를 차례로 표시한다.
        float boundary = AttackTakeoffTime;
        if (animation.normalizedTime >= boundary - AnimationTimeTolerance)
        {
            boundary = animation.normalizedTime < AttackDescentTime - AnimationTimeTolerance
                ? AttackDescentTime
                : AttackImpactTime;
        }
        float remaining = Mathf.Max(0f, boundary - animation.normalizedTime);
        _animator.speed = Mathf.Min(1f / _stateDuration, remaining / Time.deltaTime);
    }

    // 갱신 후의 animation과 실제 공격 시간이 모두 착지에 도달했을 때만 타격한다.
    private void LateUpdate()
    {
        if (!TryGetAttackAnimation(out AnimatorStateInfo animation) ||
            animation.normalizedTime < AttackImpactTime - AnimationTimeTolerance ||
            _stateTime < _stateDuration * AttackImpactTime)
        {
            return;
        }

        _attackLanded = true;

        TryHitPlayer();
        SpawnLandingDust(true);
        LandingDustPool.Instance?.PlayAttackImpact(_rd.position, _attackHitRange);

        float landingHold = Mathf.Min(_stopDuration, AttackLandingHold);
        if (landingHold > 0f)
        {
            PauseMotion(landingHold);
        }
        else
        {
            _animator.speed = 1f / _stateDuration;
        }
    }

    private bool CanLandAttack()
    {
        return _state == MotionState.Attack && !_attackLanded && _enemy.CanAct &&
            _enemy.Target != null && _stopRemaining <= 0f && Time.timeScale > 0f;
    }

    // 보스는 쿨다운이 끝나고 장애물 앞 착지 위치에서도 피해 반경이 닿을 때 공격한다.
    private bool CanBeginBossAttack()
    {
        Vector2 target = _enemy.Target.position;
        if (_attackCooldownRemaining > 0f ||
            (target - _rd.position).sqrMagnitude > _attackRange * _attackRange)
        {
            return false;
        }

        if (_navigation == null)
        {
            return true;
        }

        Vector2 landing = _navigation.LimitTravel(_rd.position, target);
        return (target - landing).sqrMagnitude <= _attackHitRange * _attackHitRange;
    }

    private void BeginJump(bool attack)
    {
        if (attack)
        {
            SetAttackTrajectory();
            _attackCooldownRemaining = _attackCooldown;
            _attackLanded = false;
            _attackRecoveryRemaining = Mathf.Max(0f, _stopDuration - AttackLandingHold);
        }
        else
        {
            // 추적 도약에만 경유지를 사용하고 실제 공격 대상은 유지한다.
            Vector2 target = _enemy.Target.position;
            Vector2 waypoint = _navigation?.GetWaypoint(_rd.position, target) ?? target;
            SetJumpTrajectory(waypoint, _jumpDuration, 1f);
        }

        ChangeState(attack ? MotionState.Attack : MotionState.Jump);
    }

    private void SetAttackTrajectory()
    {
        float flight = AttackImpactTime - AttackTakeoffTime;
        // 준비가 길어져도 속도 상한이 허용하는 공격 도달 거리를 유지한다.
        float speedMultiplier = _attackMoveSpeedMultiplier * AttackTravelReference / flight;
        // 이륙 직전 플레이어가 나무 뒤로 이동해도 장애물까지만 전진한다.
        Vector2 target = _enemy.Target.position;
        Vector2 landing = _navigation?.LimitTravel(_rd.position, target) ?? target;
        SetJumpTrajectory(landing, _attackDuration * flight, speedMultiplier);
    }

    // 선택한 지점까지 도약할 방향과 속도만 계산한다.
    private void SetJumpTrajectory(Vector2 destination, float duration, float speedMultiplier)
    {
        Vector2 offset = destination - _rd.position;
        _jumpDirection = offset.normalized;

        // 도약 중 목표 지점을 지나치지 않도록 속도를 제한한다.
        _jumpSpeed = Mathf.Min(
            Mathf.Max(0f, _enemy.MoveSpeed) * speedMultiplier,
            offset.magnitude / Mathf.Max(0.01f, duration));
    }

    private void ChangeState(MotionState state)
    {
        _state = state;
        _stateTime = 0f;
        float duration = state switch
        {
            MotionState.Prepare => _prepareDuration,
            MotionState.Jump => _jumpDuration,
            MotionState.Land => _landDuration,
            MotionState.Attack => _attackDuration,
            _ => 1f
        };

        _stateDuration = Mathf.Max(0.01f, duration);

        // 현재 프로젝트의 모든 클립이 1초라는 전제.
        _animator.speed = 1f / _stateDuration;
        _animator.Play(AnimationStates[(int)state], 0, 0f);
    }

    private void SpawnLandingDust(bool attack = false)
    {
        GrassInteraction.ReportLanding(_rd.position, _enemy.EnemyState.Size, attack);

        if (LandingDustPool.Instance == null)
            return;

        float height = attack ? _attackHopHeight : _hopHeight;
        float duration = attack ? _attackDuration * AttackTravelReference : _jumpDuration;
        float worldHeight = height * Mathf.Abs(transform.lossyScale.y);

        // 실제 충돌 속도가 아닌 먼지 연출용 기준값.
        float strength =
            Mathf.PI * worldHeight /
            Mathf.Max(0.01f, duration);

        LandingDustPool.Instance.Play(
            _enemy.EnemyState.Element,
            _rd.position + _dustOffset,
            strength,
            _dustParticleCount * (attack ? _attackDustCountMultiplier : 1),
            attack ? _attackDustSpread : 1f,
            _enemy.EnemyState.Size);
    }

    private void TryHitPlayer()
    {
        Transform target = _enemy.Target;

        if (target == null)
        {
            return;
        }

        Vector2 offset =
            (Vector2)target.position - _rd.position;

        if (offset.sqrMagnitude > _attackHitRange * _attackHitRange)
        {
            return;
        }

        if (target.TryGetComponent<Player>(out var player))
        {
            player.TakeDamage(_enemy.EnemyState.Attack);
        }
    }

    private void PlayDeath()
    {
        StartCoroutine(DeathRoutine());
    }

    // Death 재생 → 클립 길이만큼 대기 → 제거를 순서대로 표현하기 쉬워
    // 코루틴을 사용한다. 기다리는 동안 다른 게임 동작은 계속 진행된다.
    // 실제 종료를 감지하는 방식은 아니므로 재생 클립과 _deathClip이 같고,
    // Animator 재생 속도가 1이라는 전제가 필요하다.

    // 대안:
    // - Animation Event: 클립의 지정 시점에서 제거 함수를 호출한다.
    // - 상태 타이머: Death 상태에서 시간을 누적하고 종료 시 제거한다.
    // - Awaitable: Unity 6의 async/await로 대기 흐름을 표현한다.
    private IEnumerator DeathRoutine()
    {
        if (_groundShadow != null)
        {
            _groundShadow.SetActive(false);
        }

        if (_deathClip != null)
        {
            _animator.speed = 1f;
            _animator.Play(DeathState, 0, 0f);

            yield return new WaitForSeconds(DeathDuration);
        }

        // 오브젝트를 제거하기 전에 사망 모션 종료를 전달한다.
        _enemy.NotifyDeathMotionFinished();
        Destroy(gameObject);
    }

    public bool TryKnockback(Vector2 direction, float speed, float duration)
    {
        if (!isActiveAndEnabled || !_enemy.CanAct || speed <= 0f || duration <= 0f)
        {
            return false;
        }

        _knockbackVelocity = direction * speed;
        _knockbackTimeRemaining = duration;
        return true;
    }

    // 도약에 웅덩이 감속을 적용한 뒤 넉백을 합쳐 한 번 이동한다.
    // movement는 감속 전 도약 변위다.
    private void MoveWithKnockback(Vector2 movement)
    {
        // 도약과 넉백이 모두 없으면 위치 조회와 웅덩이 검사를 생략한다.
        if (movement.sqrMagnitude == 0f && _knockbackTimeRemaining <= 0f)
        {
            return;
        }

        float stepTime = Mathf.Min(_knockbackTimeRemaining, Time.fixedDeltaTime); // 이번 넉백 시간(초)
        _knockbackTimeRemaining -= stepTime;

        // 넉백은 별도 변위이므로 도약에만 감속 배율을 곱한다.
        Vector2 position = _rd.position;
        float speedMultiplier = WaterPuddle.GetMovementMultiplier(position);
        Vector2 displacement = movement * speedMultiplier + _knockbackVelocity * stepTime;

        // 이번 프레임에 적용할 변위가 있을 때만 위치를 갱신한다.
        if (displacement.sqrMagnitude > 0f)
        {
            _rd.MovePosition(position + displacement);
        }
    }

    // 일반 피격과 치명타에 따라 몬스터의 정지 시간을 결정한다.
    public void PlayHitStop(bool isCritical = false)
    {
        // 사망 상태와 연속 피격 제한 중에는 추가 정지를 적용하지 않는다.
        if (!isActiveAndEnabled ||
            _enemy.IsDead ||
            _stopRemaining > 0f ||
            Time.time < _nextHitStopTime)
        {
            return;
        }

        float duration = _hitStopDuration;

        // 치명타 발생 시 보스와 일반 몬스터의 정지 시간을 구분한다.
        if (isCritical)
        {
            duration = _enemy.EnemyState.IsBoss
                ? _bossHitStopDuration
                : _criticalHitStopDuration;
        }

        // 정지 시간이 0이면 기존 애니메이션을 유지한다.
        if (duration <= 0f)
        {
            return;
        }

        _nextHitStopTime = Time.time + _hitStopInterval;

        PauseMotion(duration);
    }

    private void PauseMotion(float duration)
    {
        _stopRemaining = duration;
        _rd.linearVelocity = Vector2.zero;
        _animator.speed = 0f;
    }

}
