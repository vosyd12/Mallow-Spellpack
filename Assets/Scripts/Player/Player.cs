using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 로비에서 받은 출전 스탯으로 플레이어의 전투 상태를 관리한다.
public class Player : MonoBehaviour
{
    public const int StartingRunLevel = 0;
    private const float HealthRegenerationInterval = 5f;
    private const float ShieldExpireEffectDuration = 0.33f;
    private static readonly int ShieldExpireTrigger = Animator.StringToHash("Expire");

    [SerializeField]
    private Animator _shieldEffectPrefab;

    [SerializeField]
    private GameObject _shieldBlockEffectPrefab;

    [SerializeField]
    private EnemySpawner _enemySpawner;

    [SerializeField]
    private HitReaction _hitReaction;

    [SerializeField]
    private bool _vibrateOnDamage = true; // HP가 줄었을 때 모바일 기기 진동을 사용할지 결정한다.

    private const string VibrationKey = "Mallow.Settings.VibrateOnDamage"; // 기기에 저장하는 진동 선택값의 키다.
    public bool VibrateOnDamage => _vibrateOnDamage; // 설정창이 열릴 때 표시할 현재 값이다.

    [SerializeField]
    private HealthBar _healthBar;

    [SerializeField]
    private PlayerInfo _playerInfo;

    [SerializeField]
    private Stage _stage;

    [SerializeField]
    private int StartingLevelExp = 30;

    private PlayerState _player;
    private bool _isInitialized;
    private int _levelExp;
    private float _healthRegenerationTime;
    private int _lifeStealRemainder;
    private int _experienceRemainder; // 이번 판에서 이월할 보너스 경험치(0.01 단위)

    private Rigidbody2D _rd;
    private PlayerSkill _playerSkill;
    private InputAction _moveAction;
    private Vector2 _moveVelocity;

    private Enemy _target;
    private float _targetSearchTimer;
    private float _shieldExpiresAt;
    private int _shieldRemainingAbsorption;
    private Animator _shieldEffect;

    public PlayerState PlayerState => _player;
    public EPlayerJob Job => EPlayerJob.EWizard;
    public Enemy Target => _target;
    public int MaxHP => _player.MaxHP;
    public int LevelUpScore { get; private set; } // 이번 판에 확정한 점수 카드의 합계로 구역 이동 시 유지한다.

    public bool IsDead { get; private set; }
    public bool IsLevelUpCardOpen { get; private set; }

    public bool CanAct =>
        _isInitialized &&
        !IsDead &&
        _stage != null &&
        _stage.CanFight;

    public float HorizontalMoveSpeed => CanAct ? _moveVelocity.x : 0f;

    public bool IsMoving =>
        CanAct && _moveVelocity.sqrMagnitude > 0.0001f;

    public event Action Revived;
    public event Action LeveledUp;
    public event Action Damaged;
    public event Action Died;

    // 저장된 진동 설정과 전투에 필요한 컴포넌트 및 이동 입력을 준비한다.
    private void Awake()
    {
        // 최초 실행에는 Inspector 값을 사용하고 이후에는 사용자가 고른 값을 복구한다.
        _vibrateOnDamage = PlayerPrefs.GetInt(VibrationKey, _vibrateOnDamage ? 1 : 0) != 0;
        _levelExp = StartingLevelExp;
        _rd = GetComponent<Rigidbody2D>();
        _playerSkill = GetComponent<PlayerSkill>();
        _moveAction = InputSystem.actions?.FindAction("Player/Move");

        if (_moveAction == null)
        {
            Debug.LogError("프로젝트 입력 에셋의 Player/Move를 확인하세요.", this);
        }
    }

    // useVibration은 실제 HP 손실 시 진동을 허용할지 결정하는 설정창 선택값이다.
    public void SetVibrateOnDamage(bool useVibration)
    {
        _vibrateOnDamage = useVibration;
        PlayerPrefs.SetInt(VibrationKey, useVibration ? 1 : 0);
        PlayerPrefs.Save();
    }

    // 출전 시 플레이어의 능력치와 이번 판의 경험치 및 카드 점수를 초기화한다.
    // startingState는 로비 강화와 장착 카드 효과를 반영한 출전 능력치다.
    public void InitializeRun(PlayerState startingState)
    {
        // 구역 이동 등으로 다시 호출되어도 진행 중인 판의 상태를 유지한다.
        if (_isInitialized)
        {
            return;
        }

        // 최대 HP가 유효하지 않으면 전투를 시작하지 않는다.
        if (startingState.MaxHP <= 0)
        {
            Debug.LogError("출전 스탯의 최대 HP를 확인하세요.", this);
            return;
        }

        // 로비에서 계산한 스탯을 적용하고 이번 판의 진행 상태를 시작한다.
        _player = startingState;
        _player.HP = _player.MaxHP;
        _player.Level = StartingRunLevel;
        _player.Exp = 0;
        _experienceRemainder = 0;
        _levelExp = StartingLevelExp;
        LevelUpScore = 0;
        _isInitialized = true;

        // 초기화한 체력과 성장 상태를 전투 화면에 반영한다.
        _healthBar.SetHealth(_player.HP, _player.MaxHP);
        RefreshPlayerInfo();
    }

    // 행동 가능한 전투 프레임에서만 회복, 대상 탐색과 이동 입력을 갱신한다.
    private void Update()
    {
        UpdateShieldEffect();

        // 설정창이 열려 있는 동안 키보드 이동과 자동 공격 대상 갱신도 멈춘다.
        if (!CanAct || IsLevelUpCardOpen || Time.timeScale <= 0f)
        {
            _moveVelocity = Vector2.zero;
            return;
        }

        UpdateHealthRegeneration();
        UpdateTarget();

        Vector2 input = _moveAction?.ReadValue<Vector2>() ?? Vector2.zero;
        float speed = Mathf.Max(0f, _player.MoveSpeed);

        // 대각선 속도를 제한하면서 스틱의 입력 세기를 유지한다.
        _moveVelocity = Vector2.ClampMagnitude(input, 1f) * speed;
    }

    // 전투에 참여할 수 있는 시간만 누적해 주기적으로 체력을 회복한다.
    private void UpdateHealthRegeneration()
    {
        if (_player.HpRegeneration <= 0)
        {
            return;
        }

        _healthRegenerationTime += Time.deltaTime;

        if (_healthRegenerationTime < HealthRegenerationInterval)
        {
            return;
        }

        _healthRegenerationTime -= HealthRegenerationInterval;

        RestoreHealth(_player.HpRegeneration);
    }

    // 적에게서 실제로 줄어든 HP를 기준으로 흡수하며, 1 HP 미만은 다음 타격에 넘긴다.
    public void ApplyLifeSteal(int appliedDamage)
    {
        if (!_isInitialized || 
            IsDead || appliedDamage <= 0 || 
            _player.HP >= _player.MaxHP)
        {
            return;
        }

        int lifeStealPercent = Mathf.RoundToInt(_player.LifeSteal * 100f);

        if (lifeStealPercent <= 0)
        {
            return;
        }

        // 회복량 중 부족한 HP만 채우고 1 HP 미만은 다음 타격에 넘긴다.
        int recovery = GetBonus(appliedDamage, lifeStealPercent, ref _lifeStealRemainder);
        RestoreHealth(Math.Min(recovery, _player.MaxHP - _player.HP));
    }

    // 기준량 amount에 정수 비율 percent(%)를 적용하고 이번에 지급할 정수 몫을 반환한다.
    // remainder는 흡수와 경험치가 각각 보관하는 1/100 단위의 이월분이다.
    private static int GetBonus(int amount, int percent, ref int remainder)
    {
        int hundredths = amount * percent + remainder; // 이전 이월분을 합친 총량(1/100 단위)
        remainder = hundredths % 100;
        return hundredths / 100;
    }

    // 보호막과 무관하게 현재 HP의 부족분까지만 회복한다.
    private void RestoreHealth(int amount)
    {
        int restoredHP = 
            Mathf.Min(amount, _player.MaxHP - _player.HP);

        if (restoredHP <= 0)
        {
            return;
        }

        _player.HP += restoredHP;

        if (_player.HP == _player.MaxHP)
        {
            _lifeStealRemainder = 0;
        }

        _healthBar.SetHealth(_player.HP, _player.MaxHP);
    }

    private void FixedUpdate()
    {
        if (!CanAct)
        {
            return;
        }

        Vector2 nextPosition = _rd.position + _moveVelocity * Time.fixedDeltaTime;

        _rd.MovePosition(nextPosition);
    }

    private void UpdateTarget()
    {
        if (_enemySpawner == null)
        {
            _target = null;
            return;
        }

        _targetSearchTimer -= Time.deltaTime;

        if (_targetSearchTimer > 0f)
        {
            return;
        }

        // 탐색 주기 사이에는 기존 대상을 유지한다.
        _target = _enemySpawner.FindNearestEnemy(_rd.position);
        _targetSearchTimer = 0.2f;
    }

    // 구슬을 획득할 때 보너스를 한 번 더하고 1 미만은 다음 구슬로 넘긴다.
    public void GainExperience(int amount)
    {
        if (!_isInitialized || amount <= 0)
        {
            return;
        }

        int percent = Mathf.RoundToInt(_player.ExperienceGainBonus * 100f); // 경험치 증가율(%)
        int bonus = GetBonus(amount, percent, ref _experienceRemainder); // 이번 구슬의 추가 경험치
        _player.Exp += amount + bonus;

        RefreshPlayerInfo();
    }

    // 일반 적과 보스의 타격을 판정하고 실제 HP 손실에 맞춰 피격 반응을 재생한다.
    // damage는 회피·보호막·방어력을 적용하기 전의 공격 피해량이다.
    public void TakeDamage(int damage)
    {
        // 전투 불가 상태나 유효하지 않은 타격은 보호막과 HP를 소모하지 않는다.
        if (!CanAct || 
            _player.HP <= 0 || 
            damage <= 0)
        {
            return;
        }

        // 회피한 공격은 보호막 판정과 피격 반응을 모두 건너뛴다.
        if (_player.EvasionChance >= 1f ||
            (_player.EvasionChance > 0f && 
            UnityEngine.Random.value < _player.EvasionChance))
        {
            return;
        }

        // 타격 직전에 흡수량과 남은 시간이 있으면 보호막이 이 타격을 처리한다.
        if (_shieldRemainingAbsorption > 0 && Time.time < _shieldExpiresAt)
        {
            int remainingAfterHit = _shieldRemainingAbsorption - damage; // 이번 타격 후 보호막 유지 여부를 결정할 잔여 흡수량
            SkillVfx.Current?.Block(transform.position, remainingAfterHit);

            // 보호막이 버티면 흡수량만 갱신하고 이번 타격을 끝낸다.
            if (remainingAfterHit > 0)
            {
                _shieldRemainingAbsorption = remainingAfterHit;
                return;
            }

            // 보호막을 소진시킨 타격까지 막는다. 다음 타격부터 HP를 차감한다.
            ClearShield();

            if (_shieldBlockEffectPrefab != null)
            {
                Instantiate(_shieldBlockEffectPrefab, transform.position, Quaternion.identity);
            }

            return;
        }

        // 방어력을 적용해도 최소 1의 피해를 주고, 남은 HP까지만 차감한다.
        int previousHP = _player.HP; // 체력바에 실제 손실량을 표시하기 위한 피격 직전 HP
        int healthDamage = Mathf.Max(1, damage - _player.Defense); // 방어력을 적용한 후 HP에서 차감할 피해량
        _player.HP = Mathf.Max(0, previousHP - healthDamage);

        // 피격 설정과 실제 체력 감소는 공통으로 확인하고 진동 장치는 모바일 빌드에서만 호출한다.
        if (_vibrateOnDamage && _player.HP < previousHP)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        _healthBar.ShowDamage(
            previousHP,
            _player.HP,
            _player.MaxHP);

        _hitReaction.Play();

        if (_player.HP <= 0)
        {
            Die();
            return;
        }

        Damaged?.Invoke();
    }

    private void Die()
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        ClearShield();
        _moveVelocity = Vector2.zero;
        _target = null;

        _rd.linearVelocity = Vector2.zero;
        _rd.simulated = false;

        _healthBar.Hide();
        Died?.Invoke();
    }

    private void RefreshPlayerInfo()
    {
        if (_playerInfo == null)
        {
            return;
        }

        _playerInfo.SetInfo(_player.Level, _player.Exp, _levelExp);
    }

    // amount는 확정한 카드의 고정 점수다. 영구 강화 포인트 환산은 회차 종료 시 처리한다.
    public void AddLevelUpScore(int amount)
    {
        if (IsLevelUpCardOpen && amount > 0)
            LevelUpScore += amount;
    }

    // 스킬을 모두 강화한 뒤에도 경험치를 소비하고 점수 카드를 선택할 수 있게 한다.
    public void TryLevelUp()
    {
        if (!CanAct || 
            IsLevelUpCardOpen || 
            _player.Exp < _levelExp)
        {
            return;
        }

        // 카드 후보를 공급할 컴포넌트 자체가 누락된 경우만 진행을 막는다.
        if (_playerSkill == null)
        {
            return;
        }

        _player.Exp -= _levelExp;
        _player.Level++;
        _levelExp = (int)(_levelExp * 1.1f);

        RefreshPlayerInfo();
        LeveledUp?.Invoke();
    }

    public void Revive(Vector2 spawnPosition)
    {
        if (!IsDead)
        {
            return;
        }

        // 부활은 현재 판의 성장 상태를 유지하고 HP와 움직임을 복구한다.
        _player.HP = _player.MaxHP;
        _healthRegenerationTime = 0f;
        _lifeStealRemainder = 0;
        _moveVelocity = Vector2.zero;
        _target = null;
        _targetSearchTimer = 0f;

        _rd.position = spawnPosition;
        _rd.linearVelocity = Vector2.zero;
        _rd.angularVelocity = 0f;
        _rd.simulated = true;

        IsDead = false;

        _hitReaction.ResetEffect();
        _healthBar.Hide();
        _healthBar.SetHealth(_player.HP, _player.MaxHP);

        Revived?.Invoke();
    }

    public void SetLevelUpCardOpen(bool isOpen)
    {
        IsLevelUpCardOpen = isOpen;

        if (isOpen)
        {
            _moveVelocity = Vector2.zero;
        }
    }

    // 보호막을 부여하거나 현재 레벨의 흡수량과 지속시간으로 갱신한다.
    public bool TryGrantShield(int absorption, float duration)
    {
        // 전투 중 유효한 흡수량과 지속시간을 받은 경우에만 보호막을 갱신한다.
        if (!CanAct || IsLevelUpCardOpen || absorption <= 0 || duration <= 0f)
        {
            return false;
        }

        // 이미 만료된 보호막은 기존 소멸 연출로 넘긴 뒤 새 상태를 적용한다.
        UpdateShieldEffect();
        _shieldRemainingAbsorption = absorption;
        SkillVfx.Current?.Shield(transform, duration, absorption);
        _shieldExpiresAt = Time.time + duration;

        // 재발동 시 기존 보호막이 표시 중이면 같은 효과를 계속 사용한다.
        if (_shieldEffect == null && _shieldEffectPrefab != null)
        {
            _shieldEffect = Instantiate(_shieldEffectPrefab, transform.position, Quaternion.identity);
            _shieldEffect.transform.SetParent(transform, true);
        }

        return true;
    }

    // 만료와 강제 해제 모두 흡수와 공통 효과를 끝내고, 본체 연출은 호출자가 정리한다.
    private void ResetShieldState()
    {
        SkillVfx.Current?.EndShield();
        _shieldExpiresAt = 0f;
        _shieldRemainingAbsorption = 0;
    }

    // 유지 시간이 끝난 보호막의 상태를 지우고 기존 소멸 연출을 재생한다.
    private void UpdateShieldEffect()
    {
        if (_shieldExpiresAt <= 0f || 
            Time.time < _shieldExpiresAt)
        {
            return;
        }

        ResetShieldState();

        if (_shieldEffect != null)
        {
            _shieldEffect.SetTrigger(ShieldExpireTrigger);
            Destroy(_shieldEffect.gameObject, ShieldExpireEffectDuration);
            _shieldEffect = null;
        }
    }

    // 파괴·사망·비활성화 시 보호막의 상태와 본체 효과를 즉시 정리한다.
    private void ClearShield()
    {
        ResetShieldState();

        if (_shieldEffect != null)
        {
            _shieldEffect.gameObject.SetActive(false);
            Destroy(_shieldEffect.gameObject);
            _shieldEffect = null;
        }
    }

    private void OnDisable()
    {
        ClearShield();
    }
}
