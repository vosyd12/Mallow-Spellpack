using System.Collections;
using UnityEngine;

// 일반 전투, 카드 선택, 보스전과 스테이지 재시작의 진행 순서를 관리한다.
public class Stage : MonoBehaviour
{
    [SerializeField]
    private int _stageNumber = 1;

    [SerializeField]
    private StageScenery _stageScenery;

    [SerializeField]
    private StageInfo _stageInfo;

    [SerializeField, Min(1)]
    private int _killsForBoss = 30;

    [SerializeField]
    private Player _player;

    [SerializeField]
    private ScreenTransition _screenTransition;

    [SerializeField, Min(0f)]
    private float _blackHoldDuration = 0.5f;

    [SerializeField]
    private EnemySpawner _enemySpawner;

    [SerializeField]
    private Transform _playerSpawnPoint;


    [SerializeField, Min(0.1f)]
    private float _bossIntroDuration = 1f;

    [SerializeField, Range(0.2f, 1f)]
    private float _bossZoomFactor = 0.5f;

    [SerializeField]
    private AnimationCurve _bossIntroCurve;

    [SerializeField]
    private float _bossFightDuration = 15f;

    [SerializeField]
    private RunResultPanel _runResultPanel;

    [Header("정산 배점")]
    [SerializeField, Min(0)] 
    private int _smallSlimePoints;
    [SerializeField, Min(0)] 
    private int _mediumSlimePoints;
    [SerializeField, Min(0)] 
    private int _largeSlimePoints;
    [SerializeField, Min(0)] 
    private int _bossPoints;
    [SerializeField, Min(0)] 
    private int _stageClearPoints;

    private int _smallKills;
    private int _mediumKills;
    private int _largeKills;
    private int _bossKills;
    private int _clearedStages;
    private bool _isRunEnding;

    private float _bossFightEndsAt = -1f;

    private bool _isRestarting;

    public bool IsRestarting => _isRestarting;

    private int _killCount;

    private int _stageMaxKill = 100;

    private float _bossProgress;

    private Enemy _activeBoss;

    public int StageNumber => _stageNumber;

    private bool _isBossIntroPlaying;

    private bool CanContinueStage =>
        _player != null && !_player.IsDead && !_isRestarting;

    public bool CanSpawnNormalEnemies =>
        CanContinueStage && !_isBossIntroPlaying && _activeBoss == null;

    public bool CanFight =>
        CanContinueStage && !_isBossIntroPlaying &&
        (_activeBoss == null || !_activeBoss.IsDead);

    private void Start()
    {
        EnterStage(_stageNumber);
    }

    private void LateUpdate()
    {
        // 게이지 만충과 플레이어 사망이 겹치면 재시작을 우선한다.
        GameOver();
        UpdateBossTimer();

        if(!CanFight)
        {
            return;
        }

        // 마지막 적 처지로 레벨업과 보스 조건이 겹치면 카드를 먼저 연다.
        _player.TryLevelUp();

        if(_player.IsLevelUpCardOpen)
        {
            return;
        }

        if (_killCount >= _killsForBoss && 
            CanSpawnNormalEnemies)
        {
            TryStartBossIntro();
        }
    }

    private void TryStartBossIntro()
    {
        Camera camera = Camera.main;
        if (camera == null || 
           _enemySpawner == null ||
           !_enemySpawner.TrySpawnBoss(out Enemy boss))
        {
            return;
        }

        _activeBoss = boss;
        _isBossIntroPlaying = true;
        // 보스가 활성 상태인 동안 체력 변경을 기존 게이지에 반영한다.
        boss.HealthChanged += RefreshStageInfo;
        RefreshStageInfo();

        ClearBullets();
        _stageInfo?.ShowBossIntro(Mathf.CeilToInt(_bossFightDuration));

        StartCoroutine(BossIntroRoutine(camera, boss.transform.position));
    }

    private IEnumerator BossIntroRoutine(Camera camera, Vector3 bossPosition)
    {
        Vector3 originalPosition = camera.transform.position;
        float originalSize = camera.orthographicSize;
        bossPosition.z = originalPosition.z;

        bool resumeFollow =
            camera.TryGetComponent<PlayerCameraFollow>(out var follow) &&
            follow.enabled;

        if(resumeFollow)
        {
            follow.enabled = false;
        }

        try
        {
            float elapsed = 0f;
            while (elapsed < _bossIntroDuration && 
                CanContinueStage)
            {
                float progress = 
                    elapsed / _bossIntroDuration;

                float weight = _bossIntroCurve != null && _bossIntroCurve.length > 0
                    ? Mathf.Clamp01(_bossIntroCurve.Evaluate(progress))
                    : Mathf.SmoothStep(0f, 1f, Mathf.PingPong(progress * 2f, 1f));

                // 보스 등장 연출에 사용할 위치와 확대 크기를 계산한다.
                Vector3 position = Vector3.Lerp(
                    originalPosition,
                    bossPosition,
                    weight);

                float size = Mathf.Lerp(
                    originalSize,
                    originalSize * _bossZoomFactor,
                    weight);

                // 카메라 추적 컴포넌트가 있으면 공통 경계 계산을 적용한다.
                if (follow != null)
                {
                    follow.ApplyCameraView(position, size);
                }

                else
                {
                    camera.transform.position = position;
                    camera.orthographicSize = size;
                }

                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        finally
        {
            // 연출 종료나 재시작 시 원래 전투 구도를 복구한다.
            // 보스 연출 종료 시 현재 화면 비율에 맞춰 카메라를 복구한다.
            if (follow != null)
            {
                follow.ApplyCameraView(originalPosition, originalSize);
            }
            else
            {
                camera.transform.position = originalPosition;
                camera.orthographicSize = originalSize;
            }
            _isBossIntroPlaying = false;

            // 카메라 복귀 후 숫자 카운트다운과 모래시계를 함께 시작한다.
            if (CanFight && 
                _activeBoss != null)
            {
                _bossFightEndsAt = Time.time + _bossFightDuration;
                _stageInfo?.StartBossTimerAnimation();
            }

            if(resumeFollow)
            {
                follow.enabled = true;
            }
        }
    }

    public void EnterStage(int stageNumber)
    {
        if (stageNumber < 1)
        {
            Debug.LogWarning("스테이지 번호는 1 이상이여야 합니다.", this);
            return;
        }

        if (_stageScenery == null)
        {
            Debug.LogError("StageScenery를 연결해주세요.", this);
            return;
        }

        if (_activeBoss != null)
        {
            _activeBoss.HealthChanged -= RefreshStageInfo;
        }

        _stageNumber = stageNumber;
        _activeBoss = null;
        ResetBossPresentation();

        _killCount = 0;
        _bossProgress = 0f;

        _stageScenery.Rebuild();
        RefreshStageInfo();
    }

    public void SetBossProgress(float progress)
    {
        _bossProgress = Mathf.Clamp01(progress);

        RefreshStageInfo();
    }

    private void RefreshStageInfo()
    {
        if (_stageInfo == null)
        {
            return;
        }

        bool showingBossHealth = _activeBoss != null;
        float gaugeRatio = showingBossHealth ? _activeBoss.HealthRatio : _bossProgress;

        _stageInfo.SetInfo(_stageNumber, gaugeRatio);
    }

    public void GameOver()
    {
        // LateUpdate에서 반복 호출되므로 사망 정산은 한 번만 시작한다.
        if (_isRunEnding || 
            _isRestarting || 
            _player == null || 
            !_player.IsDead)
        {
            return;
        }

        _isRunEnding = true;
        ResetBossPresentation();

        ClearBullets();
        StartCoroutine(ShowRunResult());
    }

    private IEnumerator ShowRunResult()
    {
        var small = (Count: _smallKills, 
                     Score: _smallKills * _smallSlimePoints);

        var medium = (Count: _mediumKills, 
                      Score: _mediumKills * _mediumSlimePoints);

        var large = (Count: _largeKills, 
                     Score: _largeKills * _largeSlimePoints);

        var boss = (Count: _bossKills, 
                    Score: _bossKills * _bossPoints);

        var stages = (Count: _clearedStages, 
                      Score: _clearedStages * _stageClearPoints);

        int totalScore = small.Score + medium.Score + large.Score
            + boss.Score + stages.Score;

        // 100점당 1포인트를 지급하며 최소 지급량은 1이다.
        int earnedPoints = Mathf.Max(1, totalScore / 100);
        PermanentUpgradePoints.Add(earnedPoints);

        if (_screenTransition != null)
        {
            yield return _screenTransition.Cover();
        }

        _runResultPanel.Show(
            _stageNumber, small, medium, large, boss, stages,
            totalScore, earnedPoints);
    }


    private void BeginStageRestart()
    {
        if(_isRestarting)
        {
            return;
        }

        if (_screenTransition == null ||
            _enemySpawner == null ||
            _playerSpawnPoint == null)
        {
            Debug.LogError("스테이지 재시작에 필요한 참조를 확인하세요.", this);
            return;
        }

        // 화면 전환을 시작하기 전에 전투와 중복 재시작을 막는다.
        _isRestarting = true;
        ResetBossPresentation();
        StartCoroutine(RestartRoutine());
    }

    public void BossGauge()
    {
        if( _isRestarting || 
            _killCount >= _killsForBoss)
        {
             return;
        }

        _killCount++;
        SetBossProgress((float)_killCount / _killsForBoss);
    }

    public void CompleteStage()
    {
        _clearedStages++;
        _killsForBoss = Mathf.Min(_killsForBoss + 1, _stageMaxKill);

        EnterStage(_stageNumber + 1);
    }

    // 화면을 가린 뒤 전투 상태를 초기화하고 화면을 복구한다.
    private IEnumerator RestartRoutine()
    {
        yield return _screenTransition.Cover();

        if (!_screenTransition.Succeeded)
        {
            yield break;
        }

        ResetCurrentStage();

        yield return new WaitForSecondsRealtime(_blackHoldDuration);

        yield return _screenTransition.Reveal();

        if (!_screenTransition.Succeeded)
        {
            yield break;
        }

        _isRestarting = false;
    }

    private void ResetCurrentStage()
    {
        // 기존 전투 정리
        ClearBullets();
        _enemySpawner.ClearEnemies();

        if (LandingDustPool.Instance != null)
        {
            LandingDustPool.Instance.ClearActiveEffects();
        }

        // 같은 스테이지의 배경·처치 수·보스 게이지 재구성
        EnterStage(_stageNumber);

        // 성장 데이터는 유지하고 위치·HP·행동 상태 복구
        _player.Revive(_playerSpawnPoint.position);
    }

    private void ClearBullets()
    {
        Bullet[] bullets =
            FindObjectsByType<Bullet>(FindObjectsInactive.Include);

        foreach (Bullet bullet in bullets)
        {
            bullet.gameObject.SetActive(false);
            Destroy(bullet.gameObject);
        }
    }

    public void OnBossDeathMotionFinished(Enemy enemy)
    {
        if (!CanContinueStage || 
            enemy == null ||
            enemy != _activeBoss || 
            !enemy.IsDead)
        {
            return;
        }

        ClearBullets();
        CompleteStage();
    }


    private void UpdateBossTimer()
    {
        if (_bossFightEndsAt < 0f)
        {
            return;
        }

        if (!CanFight || 
            _activeBoss == null)
        {
            ResetBossPresentation();
            return;
        }

        float remaining = _bossFightEndsAt - Time.time;

        if(remaining <= 0f)
        {
            // 타이머가 만료되면 같은 스테이지의 일반 전투로 돌아간다.
            BeginStageRestart();
            return;
        }

        _stageInfo?.SetBossTimerSeconds(Mathf.CeilToInt(remaining));
    }

    private void ResetBossPresentation()
    {
        _bossFightEndsAt = -1f;
        _stageInfo?.HideBossPresentation();
    }

    public void RegisterEnemyKill(EnemySize size, bool isBoss)
    {
        // 보스는 크기와 관계없이 보스 항목에 한 번만 집계한다.
        if (isBoss)
        {
            _bossKills++;
            return;
        }

        switch (size)
        {
            case EnemySize.Small:
                {
                    _smallKills++;
                    break;
                }

            case EnemySize.Medium:
                {
                    _mediumKills++;
                    break;
                }

            case EnemySize.Large:
                {
                    _largeKills++;
                    break;
                }
        }

        BossGauge();
    }
}