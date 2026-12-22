using UnityEngine;

// 플레이어의 이동·피격·사망 신호를 Animator 상태로 바꾸고 공격 클립 이벤트를 전달한다.
public class PlayerMotion : MonoBehaviour
{
    private enum MotionState
    {
        Locomotion,
        Hit,
        Death
    }

    private static readonly int[] AnimationStates =
  {
    Animator.StringToHash("Base.Locomotion"),
    Animator.StringToHash("Base.Hit"),
    Animator.StringToHash("Base.Death")
};

    [SerializeField] private Player _player;
    [SerializeField] private PlayerAttack _playerAttack;
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _forestFacingRoot;
    [SerializeField] private SpriteRenderer _forestArm;
    [SerializeField] private Sprite _forestLeftArm;
    [SerializeField] private Sprite _forestRightArm;
    private bool _forestFacesRight = true;
    [SerializeField] private GameObject _groundShadow;

    private SpriteRenderer[] _renderers;
    private Sprite[] _originalSprites;
    private Color[] _originalColors;

    private MotionState _state;
    private bool _hasState;

    // Attack 레이어만 관리
    private static readonly int BlendParameter =
    Animator.StringToHash("Blend");

    private static readonly int AttackState =
        Animator.StringToHash("Attack.Attack");

    private static readonly int EmptyState =
        Animator.StringToHash("Attack.Empty");

    private static readonly int MovementRateParameter = Animator.StringToHash("MovementRate");
    private static readonly int ReactionHitState = Animator.StringToHash("Reaction.Hit");
    private static readonly int ReactionEmptyState = Animator.StringToHash("Reaction.Empty");
    private const float HitStopDuration = 0.08f;  // 피격 직후 걷기·공격 키를 보존하는 시간

    private int _attackLayer;
    private int _reactionLayer;
    private float _hitStopRemaining;
    private bool _hasUpperHit;
    private bool _isReady;
    private Transform _facingRoot;
    private float _facingScaleX;
    private const float FacingDeadZone = 0.01f;  // 방향을 갱신할 최소 수평 이동 속도

    private void Awake()
    {
        if (_player == null)
        {
            _player = GetComponentInParent<Player>();
        }

        if (_playerAttack == null && 
            _player != null)
        {
            _playerAttack = _player.GetComponent<PlayerAttack>();
        }

        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        if (_player == null ||
            _playerAttack == null ||
            _animator == null ||
            _animator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "PlayerMotion의 Player, PlayerAttack, Animator를 확인해주세요.",
                this);

            enabled = false;
            return;
        }

        // 애니메이션이 사용하는 Motion과 별도로 리그의 좌우 방향을 관리한다.
        _facingRoot = _forestFacingRoot != null
            ? _forestFacingRoot
            : _animator.transform.Find("Motion/MageRig");
        if (_facingRoot != null)
        {
            _facingScaleX = Mathf.Abs(_facingRoot.localScale.x);
        }

        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        _originalSprites = new Sprite[_renderers.Length];
        _originalColors = new Color[_renderers.Length];

        for (int i = 0; i < _renderers.Length; i++)
        {
            _originalSprites[i] = _renderers[i].sprite;
            _originalColors[i] = _renderers[i].color;
        }

        _attackLayer = _animator.GetLayerIndex("Attack");
        _reactionLayer = _animator.GetLayerIndex("Reaction");
        _hasUpperHit = _facingRoot != null &&
            _reactionLayer >= 0 &&
            _animator.HasState(_reactionLayer, ReactionHitState) &&
            _animator.HasState(_reactionLayer, ReactionEmptyState);

        bool hasStates =
            _attackLayer >= 0 &&
            _animator.HasState(0, AnimationStates[0]) &&
            _animator.HasState(0, AnimationStates[1]) &&
            _animator.HasState(0, AnimationStates[2]);

        if (!hasStates ||
            !_animator.HasState(_attackLayer, AttackState) ||
            !_animator.HasState(_attackLayer, EmptyState))
        {
            Debug.LogError(
                "Player Animator의 레이어와 상태를 확인해주세요.",
                this);

            enabled = false;
            return;
        }

        _isReady = true;
    }

    private void OnEnable()
    {
        if (!_isReady)
        {
            return;
        }

        _player.Revived += RestoreMotion;
        _player.Damaged += PlayHit;
        _player.Died += PlayDeath;
        _playerAttack.AttackStarted += PlayAttack;

        _hasState = false;
        StopAttackMotion();
        ResetHitReaction();

        if (_player.IsDead)
        {
            PlayDeath();
            return;
        }

        PlayLocomotion();
    }

    private void OnDisable()
    {
        if (_player != null)
        {
            _player.Revived -= RestoreMotion;
            _player.Damaged -= PlayHit;
            _player.Died -= PlayDeath;
        }

        if (_playerAttack != null)
        {
            _playerAttack.AttackStarted -= PlayAttack;

            if (!_isReady)
            {
                _playerAttack.FinishAttack();
            }
        }

        if (_isReady)
        {
            StopAttackMotion();
            ResetHitReaction();
            _animator.speed = 1f;
        }
    }

    private void Update()
    {
        if (_player.IsDead)
        {
            return;
        }

        if (!_player.CanAct)
        {
            _animator.speed = 0f;
            return;
        }

        _animator.speed = 1f;

        // 상태를 전환하지 않고 재생 속도만 멈춰 피격 뒤 같은 걸음 위상에서 이어간다.
        if (_hitStopRemaining > 0f)
        {
            _hitStopRemaining = Mathf.Max(0f, _hitStopRemaining - Time.deltaTime);
            if (_hitStopRemaining > 0f)
            {
                return;
            }

            _animator.SetFloat(MovementRateParameter, 1f);
        }

        UpdateFacing();

        if (_state == MotionState.Hit ||
            _state == MotionState.Death)
        {
            return;
        }

        PlayLocomotion();
    }

    // 수평 이동에만 반응해 정지와 수직 이동 중에는 마지막 방향을 유지한다.
    private void UpdateFacing()
    {
        float speedX = _player.HorizontalMoveSpeed;
        // 구형 Visual과 수평 입력이 없는 상태는 현재 방향을 유지한다.
        if (_facingRoot == null || Mathf.Abs(speedX) < FacingDeadZone)
        {
            return;
        }

        // 원본 리그는 왼쪽을 보므로 우측으로 움직일 때 리그와 FirePos를 함께 반전한다.
        if (_forestFacingRoot != null)
        {
            ApplyForestFacing(speedX > 0f);
            return;
        }

        Vector3 scale = _facingRoot.localScale;
        float facingX = speedX > 0f ? -_facingScaleX : _facingScaleX;
        if (scale.x != facingX)
        {
            scale.x = facingX;
            _facingRoot.localScale = scale;
        }
    }

    private void ApplyForestFacing(bool facesRight)
    {
        _forestFacesRight = facesRight;
        Vector3 scale = _forestFacingRoot.localScale;
        scale.x = facesRight ? _facingScaleX : -_facingScaleX;
        if (_forestFacingRoot.localScale != scale)
        {
            _forestFacingRoot.localScale = scale;
        }

        if (_forestArm != null)
        {
            _forestArm.sprite = facesRight ? _forestRightArm : _forestLeftArm;
            _forestArm.flipX = !facesRight;
        }
    }

    private void PlayLocomotion()
    {
        ChangeState(MotionState.Locomotion);

        _animator.SetFloat(
            BlendParameter,
            _player.IsMoving ? 0.5f : 0f);
    }

    private void PlayAttack()
    {
        if (!_player.CanAct ||
            _state == MotionState.Death)
        {
            _playerAttack.FinishAttack();
            return;
        }

        if (_hitStopRemaining <= 0f)
        {
            PlayLocomotion();
        }

        // 공격 중에는 피격 팔 자세가 지팡이와 발사점을 덮지 않도록 한다.
        StopUpperHit();
        _animator.SetLayerWeight(_attackLayer, 1f);
        _animator.Play(AttackState, _attackLayer, 0f);
    }

    private void StopAttackMotion()
    {
        _playerAttack.FinishAttack();

        // 씬 복귀로 오브젝트가 꺼질 때는 공격 상태만 정리한다.
        if (!_animator.isActiveAndEnabled)
        {
            return;
        }

        _animator.Play(EmptyState, _attackLayer, 0f);
        _animator.SetLayerWeight(_attackLayer, 0f);
    }

    // 새 리그는 상체 반응을 분리하고 베이스 걷기와 공격의 시점은 잠시 보존한다.
    private void PlayHit()
    {
        if (!_player.CanAct)
        {
            return;
        }

        if (_hasUpperHit)
        {
            _hitStopRemaining = HitStopDuration;
            _animator.SetFloat(MovementRateParameter, 0f);
            if (!_playerAttack.IsAttacking)
            {
                _animator.SetLayerWeight(_reactionLayer, 1f);
                _animator.Play(ReactionHitState, _reactionLayer, 0f);
            }

            return;
        }

        // 구형 리그는 기존 전신 피격 처리와 공격 우선순위를 유지한다.
        if (!_playerAttack.IsAttacking)
        {
            ChangeState(MotionState.Hit, true);
        }
    }

    // 상체 피격 레이어만 비우고 걷기와 공격 재생 시점은 유지한다.
    private void StopUpperHit()
    {
        if (!_hasUpperHit || !_animator.isActiveAndEnabled)
        {
            return;
        }

        _animator.Play(ReactionEmptyState, _reactionLayer, 0f);
        _animator.SetLayerWeight(_reactionLayer, 0f);
    }

    // 사망·복귀·비활성화에서 피격 정지가 다음 상태로 넘어가지 않게 한다.
    private void ResetHitReaction()
    {
        _hitStopRemaining = 0f;
        if (_hasUpperHit)
        {
            _animator.SetFloat(MovementRateParameter, 1f);
            StopUpperHit();
        }
    }

    private void PlayDeath()
    {
        if (_hasState && _state == MotionState.Death)
        {
            return;
        }

        StopAttackMotion();
        ResetHitReaction();

        if (_groundShadow != null)
        {
            _groundShadow.SetActive(false);
        }

        ChangeState(MotionState.Death);
    }

    private void ChangeState(
        MotionState state,
        bool restart = false)
    {
        if (_hasState && _state == state && !restart)
        {
            return;
        }

        _state = state;
        _hasState = true;

        _animator.speed = 1f;
        _animator.Play(AnimationStates[(int)state], 0, 0f);
    }

    public void FireProjectile()
    {
        if (!_player.CanAct || !_playerAttack.IsAttacking)
        {
            return;
        }

        _playerAttack.MagicAttack();
    }

    private void RestoreMotion()
    {
        _playerAttack.ResetAttack();

        // 사망 클립의 이동·회전·배율 등 바인딩 상태 초기화
        _animator.Rebind();
        ResetHitReaction();

        _hasState = false;

        StopAttackMotion();
        PlayLocomotion();

        _animator.Update(0f);

        // 사망 표정과 페이드 잔여 값 복구
        for (int i = 0; i < _renderers.Length; i++)
        {
            _renderers[i].sprite = _originalSprites[i];
            _renderers[i].color = _originalColors[i];
        }

        if (_forestFacingRoot != null)
        {
            ApplyForestFacing(_forestFacesRight);
        }

        if (_groundShadow != null)
        {
            _groundShadow.SetActive(true);
        }
    }

    // Attack과 Hit 클립의 종료 시점에 호출한다.
    public void FinishAttackMotion()
    {
        if (_player.IsDead || !_playerAttack.IsAttacking)
        {
            return;
        }

        StopAttackMotion();
    }

    public void FinishHitMotion()
    {
        if (_player.IsDead)
        {
            return;
        }

        if (_hasUpperHit)
        {
            StopUpperHit();
        }
        else if (_state == MotionState.Hit)
        {
            PlayLocomotion();
        }
    }
}