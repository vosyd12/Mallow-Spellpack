using System;
using UnityEngine;

// 적의 체력과 생존 상태를 관리하고 처치 시 성장 보상과 스테이지 진행을 반영한다.
public class Enemy : MonoBehaviour
{
    [SerializeField] 
    private GameObject _traceObject;

    [SerializeField] 
    private bool _useDefaultMovement = true;

    [SerializeField]
    private float _moveSpeed;

    [SerializeField]
    private HealthBar _healthBar;

    [SerializeField]
    private int _smallMaxHP = 30;

    [SerializeField]
    private int _mediumMaxHP = 50;

    [SerializeField]
    private int _largeMaxHP = 100;

    [SerializeField]
    private int _bossMaxHP = 500;

    [SerializeField]
    private HitReaction _hitReaction;

    [SerializeField]
    private SlimeHitMotion _slimeHitMotion;

    [SerializeField]
    private EnemyState _enemy;
    public EnemyState EnemyState => _enemy;

    public Transform Target => _traceObject != null ? _traceObject.transform : null;
    public float MoveSpeed => _enemy.MoveSpeed;

    private int _maxHP;

    private Stage _stage;
    public bool CanAct =>
        !IsDead &&
        _stage != null &&
        _stage.CanFight;

    private Rigidbody2D _rd;

    private Vector3 _pos;

    public bool IsDead { get; private set; }

    public event Action Died;

    public float HealthRatio =>
    _maxHP > 0 ? (float)_enemy.HP / _maxHP : 0f;

    public event Action HealthChanged;

    private void Awake()
    {
        // 보스는 대형 외형을 사용해도 별도의 체력 기준을 적용한다.
        _maxHP = _enemy.IsBoss
            ? _bossMaxHP
            : (_enemy.Size switch
            {
                EnemySize.Small => _smallMaxHP,
                EnemySize.Medium => _mediumMaxHP,
                EnemySize.Large => _largeMaxHP,
                _ => _smallMaxHP
            });

        _enemy.HP = _maxHP;
        _enemy.MP = 50;
        _enemy.Attack = 5;
        _enemy.Defense = 1;
        _enemy.MoveSpeed = _moveSpeed;
        _enemy.AttackSpeed = 5f;

        _rd = GetComponent<Rigidbody2D>();
        _healthBar.SetHealth(_enemy.HP, _maxHP);
    }

    private void Update()
    {
        if(!CanAct)
        {
            _pos = Vector3.zero;
            return;
        }

        // 추적대상이 없을 경우 가만히
        if(_traceObject == null)
        {
            _pos = Vector3.zero;
            return;
        }

        // 캐릭터와 거리를 확인
        _pos = (_traceObject.transform.position - _rd.transform.position).normalized;
    }

    // 기본 추적 이동을 사용하는 적의 위치를 물리 프레임마다 갱신한다.
    private void FixedUpdate()
    {
        if (!CanAct)
        {
            _rd.linearVelocity = Vector2.zero;
            return;
        }

        if (!_useDefaultMovement)
        {
            return;
        }

        // 현재 위치의 웅덩이 감속을 이번 이동 변위에 한 번 적용한다.
        Vector2 position = _rd.position;
        Vector2 movement = (Vector2)_pos * _enemy.MoveSpeed * Time.fixedDeltaTime;
        float speedMultiplier = WaterPuddle.GetMovementMultiplier(position);
        _rd.MovePosition(position + movement * speedMultiplier);
    }

    // 모든 플레이어 타격은 피해 계산부터 실제 피해량에 따른 생명력 흡수까지 함께 처리한다.
    public void TakePlayerHit(
        Player attacker,
        float baseDamage,
        Vector2 hitDirection,
        Element? element = null)
    {
        DamageResult result = PlayerHitDamage.Resolve(attacker, this, baseDamage, element);
        int appliedDamage = TakeDamage(result, hitDirection);
        if (attacker != null && appliedDamage > 0)
        {
            attacker.ApplyLifeSteal(appliedDamage);
        }
    }

    // 최종 피해와 피격 반응을 적용하고 실제로 차감된 HP를 반환한다.
    private int TakeDamage(
        DamageResult result,
        Vector2 hitDirection)
    {
        // 행동할 수 없거나 유효한 피해가 없는 경우 기존 상태를 유지한다.
        if (!CanAct ||
            _enemy.HP <= 0 ||
            result.Damage <= 0)
        {
            return 0;
        }

        int previousHP = _enemy.HP;

        _enemy.HP = Mathf.Max(
            0,
            previousHP - result.Damage);
        int appliedDamage = previousHP - _enemy.HP;

        // 실제 HP 감소량과 타격 판정 정보를 체력바에 전달한다.
        _healthBar.ShowDamage(
            previousHP,
            _enemy.HP,
            _maxHP,
            result);

        // 치명타 여부에 따라 피격 발광 효과를 재생한다.
        _hitReaction.Play(result.IsCritical);

        // 보스 게이지 등 외부 UI에 체력 변경을 알린다.
        HealthChanged?.Invoke();

        // 사망 시 피격 반동보다 기존 사망 모션을 우선한다.
        if (_enemy.HP <= 0)
        {
            Die();
            return appliedDamage;
        }

        // 기존 슬라임 이동 및 공격 상태를 유지하며 HitStop을 적용한다.
        if (TryGetComponent<SlimeMotion>(out var slimeMotion))
        {
            slimeMotion.PlayHitStop(result.IsCritical);
        }

        // 치명타를 맞은 생존 몬스터에만 추가 반동 모션을 적용한다.
        if (result.IsCritical && _slimeHitMotion != null)
        {
            _slimeHitMotion.Play(
                hitDirection,
                _enemy.IsBoss);
        }

        return appliedDamage;
    }

    // 적의 사망을 처리하고 처치 보상과 경험치 구슬 생성을 요청한다.
    private void Die()
    {
        // 이미 사망한 적은 보상과 처치 수를 중복 처리하지 않는다.
        if (IsDead)
        {
            return;
        }

        IsDead = true;

        // 골드는 기존과 동일하게 몬스터 처치 시 즉시 지급한다.
        if (_traceObject != null &&
            _traceObject.TryGetComponent<Player>(out var player))
        {
            player.GainGold(_enemy.IsBoss ? 100 : 10);
        }

        _pos = Vector3.zero;
        _rd.linearVelocity = Vector2.zero;
        _rd.simulated = false;

        _healthBar.Hide();

        // 사망 위치와 몬스터 정보를 전달해 처치 집계와 구슬 생성을 요청한다.
        _stage?.RegisterEnemyKill(
            _enemy.Size,
            _enemy.IsBoss,
            transform.position);

        // 사망 연출을 처리하는 컴포넌트가 없으면 바로 제거한다.
        if (Died == null)
        {
            Destroy(gameObject);
            return;
        }

        Died.Invoke();
    }

    public void Initialize(GameObject player, Stage stage)
    {
        _traceObject = player;
        _stage = stage;
    }

    public void NotifyDeathMotionFinished()
    {
        _stage?.OnBossDeathMotionFinished(this);
    }
}
