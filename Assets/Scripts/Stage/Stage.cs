using System.Collections;
using UnityEngine;

// 일반 전투, 카드 선택, 보스전과 구역 전환의 진행 순서를 관리한다.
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

    [SerializeField]
    private EnemySpawner _enemySpawner;

    [SerializeField]
    private ExperienceOrbSpawner _experienceOrbSpawner;

    [SerializeField, Min(0.1f)]
    private float _bossIntroDuration = 2f;

    [SerializeField, Range(0.2f, 1f)]
    private float _bossZoomFactor = 0.5f;

    [SerializeField]
    private AnimationCurve _bossIntroCurve;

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

    private int _smallKills;
    private int _mediumKills;
    private int _largeKills;
    private int _bossKills;
    private int _clearedStages;
    private bool _isRunEnding;

    private float _runStartedAt;             // 현재 회차 시작 시각
    private float _runSurvivalTime;          // 종료 시점의 생존 시간
    private int _reachedLevel;               // 종료 시점의 플레이어 레벨

    private int _nextBossLevel = BossLevelInterval;
    private int _bossKillsInArea;

    private Enemy _activeBoss;
    private bool _bossDeathPending; // 사망 등록부터 연출 완료까지 추가 보스 소환을 막는다.

    public int StageNumber => _stageNumber;

    private bool _isBossIntroPlaying;

    private bool CanContinueStage =>
        _player != null &&
        !_player.IsDead &&
        !_isRunEnding;

    public bool CanSpawnNormalEnemies => CanFight && Time.timeScale > 0f; // 정지 중 새 적 생성을 막는다.

    public bool CanFight =>
        CanContinueStage && 
        !_isBossIntroPlaying &&
        !_bossDeathPending &&
        (_activeBoss == null || 
        !_activeBoss.IsDead);

    private void Start()
    {
        _runStartedAt = Time.time;

        EnterStage(_stageNumber);
    }

    // 전투 프레임 끝에서 종료 조건, 보스전과 레벨업을 차례로 처리한다.
    private void LateUpdate()
    {
        // 일시정지 중 보스 등장과 레벨업이 설정창 위에 겹치지 않도록 진행을 멈춘다.
        if (_isRunEnding || Time.timeScale <= 0f)
        {
            return;
        }

        GameOver();

        // 회차 종료나 일시정지 중에는 새 보스와 카드 선택을 시작하지 않는다.
        if (!CanFight)
        {
            return;
        }

        // 페이지 선택이 끝난 레벨을 게이지에 반영한 뒤 보스 등장을 판단한다.
        if (_player.IsLevelUpCardOpen)
        {
            return;
        }

        if (_activeBoss == null && 
            _player.PlayerState.Level >= _nextBossLevel)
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

        _stageNumber = stageNumber;
        _activeBoss = null;
        _bossDeathPending = false;
        ResetBossPresentation();

        _bossKillsInArea = 0;

        _stageScenery.Rebuild();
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

        EndRun();
    }


    // 회차 종료를 확정하고 정산에 필요한 데이터를 저장한다.
    private void EndRun()
    {
        // 이미 종료가 확정된 회차를 중복 정산하지 않는다.
        if (_isRunEnding)
        {
            return;
        }

        // 사망으로 인한 중복 정산을 막고 생존 기록을 확정한다.
        _isRunEnding = true;
        CaptureRunResult();
        ResetBossPresentation();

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
    }

    // 현재 회차의 점수와 보상을 계산하고 종료 연출 후 정산창을 표시한다.
    private IEnumerator ShowRunResult()
    {
        // small, medium, large, boss는 각각 소형·중형·대형·보스의 처치 수와 점수다.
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

        int baseScore = small.Score + medium.Score + large.Score + boss.Score; // 보너스 적용 전 처치 점수
        int bonusPercent = Mathf.Clamp(Mathf.RoundToInt(_player.PlayerState.ScoreBonus * 100f), 0, 100); // 처치 점수 증가율(%)
        // 장착 카드의 증가율은 처치 점수에만 적용하고 레벨업 카드의 고정 점수를 한 번 더한다.
        int killBonus = (int)((long)baseScore * bonusPercent / 100); // 처치 점수에서 계산한 추가 점수
        int bonusScore = killBonus + _player.LevelUpScore; // 정산창에 표시할 추가 점수 합계
        int totalScore = baseScore + bonusScore; // 포인트 환산에 사용할 최종 점수

        // 기존 정산 공식에 따라 영구 강화 포인트를 한 번만 지급한다.
        int earnedPoints = Mathf.Max(1, totalScore / 100); // 이번 회차의 영구 강화 포인트

        PermanentUpgradePoints.Add(earnedPoints);


        // 게임 종료 전용 연출이 연결되어 있으면 해당 연출을 우선 재생한다.
        if (_gameOverPresentation != null &&
            _gameOverPresentation.isActiveAndEnabled)
        {
            yield return _gameOverPresentation.Play();
        }

        // 전용 연출이 준비되지 않은 경우 기존 화면 전환을 유지한다.
        else if (_screenTransition != null)
        {
            yield return _screenTransition.Cover();
        }

        // 종료 연출 후 result에 표시값을 묶어 전달한다. 포인트는 위에서 이미 지급했다.
        var result = new RunResultData(
            _stageNumber,
            _runSurvivalTime,
            _reachedLevel,
            small,
            medium,
            large,
            boss,
            _clearedStages,
            totalScore,
            earnedPoints,
            bonusScore);
        _runResultPanel.Show(result);
    }

    // 구역의 마지막 보스 처리가 확정된 뒤에만 다음 맵을 연다.
    private void CompleteStage()
    {
        _clearedStages++;
        ClearStageCombatEffects();
        EnterStage(_stageNumber + 1);
    }

    // 새 구역에 이전 적과 탄환, 착지 효과가 남지 않게 한다.
    private void ClearStageCombatEffects()
    {
        ClearBullets();
        _enemySpawner?.ClearEnemies();
        LandingDustPool.Instance?.ClearActiveEffects();
    }

    // 보스 등장과 구역 전환에서 비행 중인 탄환만 각 발사자에게 반환한다.
    private void ClearBullets()
    {
        foreach (Bullet bullet in FindObjectsByType<Bullet>(FindObjectsInactive.Exclude)) // 씬의 활성 탄환
        {
            bullet.Release();
        }
    }

    // 사망 연출을 마친 enemy가 현재 보스인 경우에만 처치를 확정한다.
    public void OnBossDeathMotionFinished(Enemy enemy)
    {
        if (!CanContinueStage || 
            enemy == null ||
            enemy != _activeBoss || 
            !enemy.IsDead)
        {
            return;
        }

        FinishBossKill();
    }

    // 연출 도중 보스가 사라지거나 통지가 누락돼도 처치 한 건을 복구한다.
    // boss는 사망 당시 참조로, 파괴 후에도 다른 보스와 구분할 때 사용한다.
    private IEnumerator RecoverBossKill(Enemy boss)
    {
        // 정상 사망 코루틴이 먼저 완료하도록 같은 클립 길이와 한 프레임을 기다린다.
        if (boss.TryGetComponent<SlimeMotion>(out var motion) && motion.isActiveAndEnabled)
        {
            yield return new WaitForSeconds(motion.DeathDuration);
        }
        yield return null;

        // 정상 완료, 구역 교체, 회차 종료 뒤에는 중복 진행하지 않는다.
        if (!ReferenceEquals(_activeBoss, boss) || !CanContinueStage)
        {
            yield break;
        }

        // 통지 없이 남은 사망 개체가 보스 자리를 계속 차지하지 않게 한다.
        if (boss != null)
        {
            Destroy(boss.gameObject);
        }
        FinishBossKill();
    }

    // 두 완료 경로 모두 참조를 먼저 비워 중복 처치를 막는다.
    private void FinishBossKill()
    {
        _activeBoss = null;
        _bossDeathPending = false;
        ResetBossPresentation();

        // 같은 구역에서 다음 레벨의 보스를 이어서 만난다.
        _nextBossLevel += BossLevelInterval;
        _bossKillsInArea++;
        if (_bossKillsInArea >= _bossKillsPerArea)
        {
            CompleteStage();
        }
    }

    // 보스 처치와 구역 전환 시 남은 위치 안내를 정리한다.
    private void ResetBossPresentation()
    {
        _stageInfo?.HideBossPresentation();
    }

    // 몬스터 처치 정보를 집계하고 사망 위치에 경험치 구슬 생성을 요청한다.
    // size와 isBoss는 처치 집계 구분, deathPosition은 구슬의 월드 위치다.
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

            // 사망이 기록된 보스만 감시한다. 살아 있는 보스의 삭제는 처치로 세지 않는다.
            if (_activeBoss != null && _activeBoss.IsDead)
            {
                _bossDeathPending = true;
                StartCoroutine(RecoverBossKill(_activeBoss));
            }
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

    // 등장 연출이 끝나면 보스의 위치 안내를 시작한다.
    private void StartBossFight()
    {
        // 전투 조건을 충족하지 못하면 기존 보스 UI를 정리한다.
        if (!CanFight || _activeBoss == null)
        {
            ResetBossPresentation();
            return;
        }

        // 화면 밖으로 이동한 보스도 찾을 수 있게 현재 대상을 연결한다.
        _stageInfo?.TrackBoss(_activeBoss.transform, Camera.main);
    }
}