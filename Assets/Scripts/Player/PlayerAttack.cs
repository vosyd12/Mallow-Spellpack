using System;
using UnityEngine;

// 공격 대상을 고정하고 모션의 발사 신호에 맞춰 기본 공격 투사체를 생성한다.
public class PlayerAttack : MonoBehaviour
{ 
    [SerializeField] 
    private Bullet _bulletPrefab;

    private UnityEngine.Pool.ObjectPool<Bullet> _shots; // 이 발사자의 탄환만 보관하며 씬을 벗어나면 해제된다.
    [SerializeField] 
    private float _attackRange = 5f;
    [SerializeField] 
    private float _attackInterval = 1f;
    [SerializeField] 
    private Player _player;
    [SerializeField] 
    private Transform _firePos;

    [SerializeField]
    private AudioSource _shotSound; // 기본 마법 발사음의 클립과 음량을 지정하는 전용 소스

    // 강화 전 기본 공격의 최소·최대 피해다. 공격력 보정은 PlayerHitDamage에서 계산한다.
    [SerializeField, Min(1)] 
    private int _baseMinDamage = 10;
    [SerializeField, Min(1)] 
    private int _baseMaxDamage = 15;

    private Enemy _target;
    private float _attackTimer;
    private bool _hasFired;

    public bool IsAttacking { get; private set; }
    public event Action AttackStarted;

    private void Awake()
    {
        _player = GetComponent<Player>();
    }

    private void OnEnable()
    {
        if (_player != null)
        {
            _player.Died += FinishAttack;
        }
    }

    private void OnDisable()
    {
        if (_player != null)
        {
            _player.Died -= FinishAttack;
        }

        FinishAttack();
    }

    private void Update()
    {
        if(_player.IsDead ||
            !_player.CanAct)
        {
            return;
        }

        _attackTimer -= Time.deltaTime;

        if(IsAttacking ||
            _attackTimer > 0f)
        {
            return;
        }

        // PlayerMotion이 연결된 후 공격을 시작
        if (AttackStarted == null)
        {
            return;
        }

        Enemy target = _player.Target;

        if (target == null || 
            !target.isActiveAndEnabled ||
            target.IsDead)
        {
            return;
        }

        Vector2 direction = 
            target.transform.position - transform.position;

        if (direction.sqrMagnitude > _attackRange * _attackRange)
        {
            return;
        }

        // 공격 도중 검색 대상이 바뀌어도 이번 공격 대상은 유지
        _target = target;
        _hasFired = false;
        IsAttacking = true;
        _attackTimer = _attackInterval;

        AttackStarted.Invoke();
    }

    // PlayerMotion이 애니메이션 발사 시점에 호출
    public void MagicAttack()
    {
        if (_player.IsDead || 
            !_player.CanAct ||
            !IsAttacking || 
            _hasFired)
        {
            return;
        }

        // 같은 공격에서 탄환이 중복 생성되지 않도록 한다.
        _hasFired = true;

        if (_target == null ||
            !_target.isActiveAndEnabled ||
            _target.IsDead ||
            _firePos == null ||
            _bulletPrefab == null)
        {
            return;
        }

        // 발사한 탄환에 저장할 기본 피해를 계산하고 적중 때까지 유지한다.
        int damage = PlayerHitDamage.RollBasicAttack(
            _baseMinDamage, _baseMaxDamage, _player.PlayerState.AttackPower);

        // 이번 표적을 추적할 탄환을 이 발사자의 풀에서 가져온다.
        Bullet bullet = Bullet.Rent(ref _shots, _bulletPrefab, _firePos.position);

        bullet.Initialize(_target, damage, _player);

        // 유효한 표적에게 탄환을 발사한 경우에만 한 번 재생한다.
        if (_shotSound != null && _shotSound.isActiveAndEnabled && _shotSound.clip != null)
        {
            _shotSound.PlayOneShot(_shotSound.clip);
        }
    }

    public void FinishAttack()
    {
        IsAttacking = false;
        _hasFired = false;
        _target = null;
    }


    public void ResetAttack()
    {
        FinishAttack();
        _attackTimer = 0f;
    }

}