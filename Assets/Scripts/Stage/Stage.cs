using System.Collections;
using UnityEngine;

// 현재 회차가 종료된 원인을 구분한다.
public enum RunEndReason
{
    PlayerDeath,
    BossTimeOut
}

// 일반 전투, 카드 선택, 보스전과 스테이지 재시작의 진행 순서를 관리한다.
public class Stage : MonoBehaviour
{
    [SerializeField]
    private int _stageNumber = 1;

    [SerializeField]
    private StageScenery _stageScenery;

    [SerializeField]
    private StageInfo _stageInfo;

    private const int BossLevelInterval = 10;

    [SerializeField, Range(2, 3)]
    private int _bossKillsPerArea = 2;

    [SerializeField]
    private Player _player;

    [SerializeField]
    private ScreenTransition _screenTransition;

    [SerializeField, Min(0f)]
    private float _blackHoldDuration = 0.5f;

    [SerializeField]
    private EnemySpawner _enemySpawner;

    [SerializeField]
    private ExperienceOrbSpawner _experienceOrbSpawner;

    [SerializeField]
    private Transform _playerSpawnPoint;


    [SerializeField, Min(0.1f)]
    private float _bossIntroDuration = 2f;

    [SerializeField, Range(0.2f, 1f)]
    private float _bossZoomFactor = 0.5f;

    [SerializeField]
    private AnimationCurve _bossIntroCurve;

    [SerializeField]
    private float _bossFightDuration = 30f;

    [SerializeField]
    private RunResultPanel _runResultPanel;

    [SerializeField]
    private GameOverPresentation _gameOverPresentation;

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

    private float _runStartedAt;             // 현재 회차 시작 시각
    private float _runSurvivalTime;          // 종료 시점의 생존 시간
    private float? _remainingBossHealth;     // 종료 시점의 보스 체력 비율
    private int _reachedLevel;               // 종료 시점의 플레이어 레벨

    private RunEndReason _runEndReason;

    public bool IsRestarting => _isRestarting;

    private int _nextBossLevel = BossLevelInterval;
    private int _bossKillsInArea;

    private Enemy _activeBoss;

    public int StageNumber => _stageNumber;

    private bool _isBossIntroPlaying;

    private bool CanContinueStage =>
        _player != null &&
        !_player.IsDead &&
        !_isRestarting &&
        !_isRunEnding;

    public bool CanSpawnNormalEnemies => CanFight;

    public bool CanFight =>
        CanContinueStage && 
        !_isBossIntroPlaying &&
        (_activeBoss == null || 
        !_activeBoss.IsDead);

    private void Start()
    {
        _runStartedAt = Time.time;

        EnterStage(_stageNumber);
    }

    private void LateUpdate()
    {
        // 회차 종료가 확정되면 추가 전투 처리를 중단한다.
        if (_isRunEnding)
        {
            return;
        }

        GameOver();
        UpdateBossTimer();

        // 사망 또는 시간 초과로 전투가 종료되면 후속 처리를 막는다.
        if (!CanFight)
        {
            return;
        }

        // 페이지 선택이 끝난 레벨을 게이지에 반영한 뒤 보스 등장을 판단한다.
        if (_player.IsLevelUpCardOpen)
        {
            return;
        }

        UpdateBossApproach();
        if (_activeBoss == null && _player.PlayerState.Level >= _nextBossLevel)
        {
            TryStartBossIntro();
            if (_activeBoss != null)
            {
                return;
            }
        }

        _player.TryLevelUp();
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
        _stageInfo?.ShowBossIntro();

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
            // 연출이 종료되면 기존 카메라 위치와 확대 크기를 복구한다.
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

            // 연출 이전에 카메라 추적을 사용했다면 다시 활성화한다.
            if (resumeFollow && follow != null)
            {
                follow.enabled = true;
            }
        }

        StartBossFight();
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

        _bossKillsInArea = 0;

        _stageScenery.Rebuild();
        RefreshStageInfo();
    }

    private void UpdateBossApproach()
    {
        int progressStartLevel = Mathf.Max(Player.StartingRunLevel, _nextBossLevel - BossLevelInterval);
        int slots = _nextBossLevel - progressStartLevel;
        int filled = Mathf.Clamp(_player.PlayerState.Level - progressStartLevel, 0, slots);
        _stageInfo?.SetBossApproach(filled, slots);
    }

    private void RefreshStageInfo()
    {
        bool showingBossHealth = _activeBoss != null && !_isBossIntroPlaying;
        float healthRatio = showingBossHealth ? _activeBoss.HealthRatio : 0f;
        _stageInfo?.SetInfo(_stageNumber, healthRatio, showingBossHealth);
    }
    // 플레이어가 사망하면 현재 회차의 종료를 요청한다.
    public void GameOver()
    {
        // 플레이어가 없거나 살아 있다면 현재 전투를 유지한다.
        if (_player == null || 
            !_player.IsDead)
        {
            return;
        }

        EndRun(RunEndReason.PlayerDeath);
    }


    // 회차 종료를 확정하고 정산에 필요한 데이터를 저장한다.
    private void EndRun(RunEndReason reason)
    {
        // 종료 또는 재시작이 진행 중이면 중복 정산을 방지한다.
        if (_isRunEnding || 
            _isRestarting)
        {
            return;
        }

        // 추가 전투 처리를 차단하고 종료 원인을 기록한다.
        _isRunEnding = true;
        _runEndReason = reason;

        CaptureRunResult();

        // 시간 초과 시 마지막 숫자 0을 전달하고 타이머를 정지한다.
        if (reason == RunEndReason.BossTimeOut)
        {
            _bossFightEndsAt = -1f;
            _stageInfo?.ShowBossTimeOut();
        }

        else
        {
            ResetBossPresentation();
        }

        ClearBullets();

        // 회차 종료 시 남아 있는 경험치 구슬을 회수한다.
        if (_experienceOrbSpawner != null)
        {
            _experienceOrbSpawner.ClearAll();
        }

        StartCoroutine(ShowRunResult());
    }

    // 전투 상태를 정리하기 전에 정산에 필요한 값을 저장한다.
    private void CaptureRunResult()
    {
        _runSurvivalTime = Mathf.Max(0f, Time.time - _runStartedAt);
        _reachedLevel = _player.PlayerState.Level;

        // 보스가 없는 일반 전투에서는 잔여 체력 정보를 비워 둔다.
        _remainingBossHealth = _activeBoss != null
            ? Mathf.Clamp01(_activeBoss.HealthRatio)
            : (float?)null;
    }

    // 현재 회차의 점수와 보상을 계산하고 종료 연출 후 정산창을 표시한다.
    private IEnumerator ShowRunResult()
    {
        var small = (
            Count: _smallKills,
            Score: _smallKills * _smallSlimePoints);

        var medium = (
            Count: _mediumKills,
            Score: _mediumKills * _mediumSlimePoints);

        var large = (
            Count: _largeKills,
            Score: _largeKills * _largeSlimePoints);

        var boss = (
            Count: _bossKills,
            Score: _bossKills * _bossPoints);

        var stages = (
            Count: _clearedStages,
            Score: _clearedStages * _stageClearPoints);

        int totalScore = small.Score
            + medium.Score
            + large.Score
            + boss.Score
            + stages.Score;

        // 기존 정산 공식에 따라 영구 강화 포인트를 한 번만 지급한다.
        int earnedPoints = Mathf.Max(1, totalScore / 100);

        PermanentUpgradePoints.Add(earnedPoints);


        // 게임 종료 전용 연출이 연결되어 있으면 해당 연출을 우선 재생한다.
        if (_gameOverPresentation != null &&
            _gameOverPresentation.isActiveAndEnabled)
        {
            yield return _gameOverPresentation.Play(_runEndReason);
        }

        // 전용 연출이 준비되지 않은 경우 기존 화면 전환을 유지한다.
        else
        {
            // 시간 초과 시 마지막 카운트다운 표시 시간을 확보한다.
            if (_runEndReason == RunEndReason.BossTimeOut)
            {
                yield return new WaitForSecondsRealtime(0.3f);
            }

            if (_screenTransition != null)
            {
                yield return _screenTransition.Cover();
            }
        }

        ResetBossPresentation();

        _runResultPanel.Show(
            _runEndReason,
            _stageNumber,
            _runSurvivalTime,
            _reachedLevel,
            _remainingBossHealth,
            small,
            medium,
            large,
            boss,
            stages,
            totalScore,
            earnedPoints);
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

    public void CompleteStage()
    {
        _clearedStages++;
        ClearStageCombatEffects();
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
        ClearStageCombatEffects();
        EnterStage(_stageNumber);
    }

    private void ClearStageCombatEffects()
    {
        ClearBullets();
        _enemySpawner?.ClearEnemies();
        LandingDustPool.Instance?.ClearActiveEffects();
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

        enemy.HealthChanged -= RefreshStageInfo;
        _activeBoss = null;
        ResetBossPresentation();

        // 같은 구역에서 다음 레벨의 보스를 이어서 만난다.
        _nextBossLevel += BossLevelInterval;
        _bossKillsInArea++;
        if (_bossKillsInArea >= _bossKillsPerArea)
        {
            CompleteStage();
        }
        else
        {
            RefreshStageInfo();
        }

        UpdateBossApproach();
    }

    // 실제 보스전 종료 시각을 기준으로 남은 시간과 UI를 갱신한다.
    private void UpdateBossTimer()
    {
        // 진행 중인 보스전이 없거나 회차가 종료됐다면 갱신하지 않는다.
        if (_bossFightEndsAt < 0f || 
            _isRunEnding)
        {
            return;
        }

        // 보스 처치가 확정되면 시간 초과 처리와 카운트다운을 중단한다.
        if (_activeBoss == null || 
            _activeBoss.IsDead)
        {
            ResetBossPresentation();
            return;
        }

        // 전투를 계속할 수 없는 상태에서는 시간 초과를 처리하지 않는다.
        if (!CanFight)
        {
            ResetBossPresentation();
            return;
        }

        float remaining = 
            Mathf.Max(0f, _bossFightEndsAt - Time.time);

        // 제한 시간이 만료되면 시간 초과 원인으로 회차를 종료한다.
        if (remaining <= 0f)
        {
            EndRun(RunEndReason.BossTimeOut);
            return;
        }

        // 실수 단위의 남은 시간을 전달해 시계와 숫자를 함께 갱신한다.
        _stageInfo?.UpdateBossTimer(remaining, _bossFightDuration);
    }

    private void ResetBossPresentation()
    {
        _bossFightEndsAt = -1f;
        _stageInfo?.HideBossPresentation();
    }

    // 몬스터 처치 정보를 집계하고 사망 위치에 경험치 구슬 생성을 요청한다.
    public void RegisterEnemyKill(
        EnemySize size,
        bool isBoss,
        Vector3 deathPosition)
    {
        // 일반 몬스터와 보스 모두 사망 위치에 경험치 구슬을 생성한다.
        SpawnExperienceOrb(deathPosition, size, isBoss);

        // 보스는 일반 몬스터 처치 수와 별도로 집계한다.
        if (isBoss)
        {
            _bossKills++;
            return;
        }

        // 몬스터 크기에 따라 정산에 사용할 처치 수를 증가시킨다.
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
    }

    // 몬스터 정보와 현재 클리어 횟수를 구슬 생성기에 전달한다.
    private void SpawnExperienceOrb(
        Vector3 position,
        EnemySize size,
        bool isBoss)
    {
        // 생성기가 연결되지 않은 경우 설정 오류를 알리고 처치 집계는 유지한다.
        if (_experienceOrbSpawner == null)
        {
            Debug.LogError(
                "ExperienceOrbSpawner가 연결되지 않았습니다.",
                this);

            return;
        }

        // 회차 종료 중이거나 플레이어가 사망했다면 구슬을 생성하지 않는다.
        if (_isRunEnding ||
            _player == null ||
            _player.IsDead)
        {
            return;
        }

        _experienceOrbSpawner.Spawn(
            position,
            size,
            isBoss,
            _clearedStages,
            _player);
    }

    // 보스 등장 연출 종료 후 전투 제한 시간과 타이머 표시를 시작한다.
    private void StartBossFight()
    {
        // 전투 조건을 충족하지 못하면 기존 보스 UI를 정리한다.
        if (!CanFight || _activeBoss == null)
        {
            ResetBossPresentation();
            return;
        }

        // 이미 진행 중인 보스전의 제한 시간을 다시 설정하지 않는다.
        if (_bossFightEndsAt >= 0f)
        {
            return;
        }

        _bossFightEndsAt = Time.time + _bossFightDuration;
        RefreshStageInfo();

        _stageInfo?.StartBossTimer(_bossFightDuration);
        _stageInfo?.TrackBoss(_activeBoss.transform, Camera.main);
    }
}