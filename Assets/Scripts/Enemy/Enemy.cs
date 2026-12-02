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
        _enemy.Exp = 10;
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

        Vector2 nextPosition = _rd.position + (Vector2)_pos * _enemy.MoveSpeed * Time.fixedDeltaTime;

        // 캐릭터를 향해서 이동
        _rd.MovePosition(nextPosition);
    }

    public void TakeDamage(int damage)
    {
        if(!CanAct ||
            _enemy.HP <= 0 || 
            damage <= 0)
        {
            return;
        }

        int previousHP = _enemy.HP;
        _enemy.HP = Mathf.Max(0, previousHP - damage);

        _healthBar.ShowDamage(previousHP, _enemy.HP, _maxHP);
        _hitReaction.Play();

        // 외부 HUD가 방금 적용된 체력을 조회할 수 있도록 알린다.
        HealthChanged?.Invoke();

        if (_enemy.HP > 0)
        {
            if(TryGetComponent<SlimeMotion>(out var slimeMotion))
            {
                slimeMotion.PlayHitStop();
            }

            return;
        }

        Die();
    }

    private void Die()
    {
        if(IsDead)
        {
            return;
        }

        IsDead = true;

        if (_traceObject != null &&
            _traceObject.TryGetComponent<Player>(out var player))
        {
            player.GainExperience(_enemy.Exp);
            player.GainGold(_enemy.IsBoss ? 100 : 10);
        }

        _pos = Vector3.zero;
        _rd.linearVelocity = Vector2.zero;
        _rd.simulated = false;

        _healthBar.Hide();
        // 적의 크기와 보스 여부를 정산 집계에 전달한다.
        _stage?.RegisterEnemyKill(_enemy.Size, _enemy.IsBoss);

        // 사망 연출을 처리하는 컴포넌트가 없으면 바로 제거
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
