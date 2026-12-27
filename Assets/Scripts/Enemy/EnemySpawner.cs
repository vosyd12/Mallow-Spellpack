using UnityEngine;
using System.Collections.Generic;

// 스테이지의 적 생성 가능 상태를 확인하고, 생성한 적과 대상 조회를 관리한다.
public class EnemySpawner : MonoBehaviour
{
    [SerializeField, Header("스테이지 정보")]
    private Stage _stageController;            // 스테이지 진행 상태 관리

    [SerializeField]
    private Transform _stage;                  // 스테이지 좌표 변환 기준

    [SerializeField]
    private StageScenery _stageScenery;        // 배경 오브젝트 위치 검사

    [SerializeField]
    private Vector2 _stageSize =
        new Vector2(13.4f, 16.8f);             // 스테이지 로컬 가로·세로 크기

    [SerializeField, Header("플레이어 정보")]
    private GameObject _player;                // 적의 추적 대상

    [SerializeField]
    private Camera _spawnCamera;               // 적 생성 영역 검사 카메라

    [SerializeField, Header("적 생성 정보")]
    private Enemy[] _enemyPrefabs;             // 일반 적 프리팹 목록

    [SerializeField]
    private Enemy _bossPrefab;                 // 보스 프리팹

    [SerializeField]
    private Transform _enemyParent;            // 생성된 적의 부모 오브젝트

    [SerializeField, Min(0)]
    private int _stageSpawnerEnemyCount = 300;   // 일반 적 최대 유지 수량

    [SerializeField, Header("생성 위치 검사"), Min(0f)]
    private float _playerSafeDistance = 5f;    // 플레이어 최소 안전거리

    [SerializeField, Min(0f)]
    private float _maxSpawnDistance = 15f;     // 플레이어 기준 최대 생성 거리

    [SerializeField, Min(0f)]
    private float _treeSafeDistance = 1.2f;    // 나무 중심과의 최소 거리

    [SerializeField, Min(0f)]
    private float _edgePadding = 0.3f;         // 맵 경계 내부 여유 거리

    [SerializeField, Min(0f)]
    private float _viewportPadding = 0.05f;    // 화면 바깥쪽 여유 비율

    [SerializeField, Min(1)]
    private int _maxSpawnAttempts = 40;        // 생성 위치 탐색 최대 횟수

    [SerializeField, Header("보스 생성 거리"), Min(0f)]
    private float _bossMinDistance = 7f;       // 플레이어 기준 최소 거리(월드 단위)

    [SerializeField, Min(0f)]
    private float _bossMaxDistance = 10f;      // 플레이어 기준 최대 거리(월드 단위)

    private readonly EnemyNavigationGrid _bossGrid = new(); // 보스 배치와 도약에 공유하는 장애물 격자
    private readonly EnemyList _enemies = new(); // 이번 구역의 일반 적과 보스 등록 순서
    private float _nextBossAttemptTime; // 위치 탐색 실패 후 보스를 다시 시도할 전투 시각(초)
    private float _nextSpawnAttemptTime; // 일반 적 생성을 다시 시도할 전투 시각(초)

    // 구역이 바뀌면 이전 전투에서 시작한 스킬을 무효화하는 번호다.
    public int CombatVersion { get; private set; }

    // collider가 이번 스테이지에서 이동을 막는 나무 줄기인지 확인한다.
    public bool IsTreeTrunk(Collider2D collider)
    {
        // 트리거는 배치할 때 나무 충돌 목록에서 제외된다.
        if (collider.isTrigger || _stageScenery == null)
        {
            return false;
        }

        // 보스 길찾기의 등록 순서는 유지하고 접촉 판정만 같은 줄기 색인으로 검사한다.
        return _stageScenery.ContainsTrunk(collider);
    }

    // 일반 공격과 스킬이 같은 등록 순서로 적을 조회한다.
    public IReadOnlyList<Enemy> SpawnedEnemies => _enemies.Items;

    // 별도로 연결된 카메라가 없으면 메인 카메라를 사용한다.
    private void Awake()
    {
        // Inspector에서 지정한 카메라가 있으면 해당 참조를 유지한다.
        if (_spawnCamera == null)
        {
            _spawnCamera = Camera.main;
        }
    }

    // 매 프레임 파괴된 적의 자리를 비운 뒤 전투 상태와 일반 적 생성 주기를 확인한다.
    private void Update()
    {
        _enemies.RemoveDestroyed();

        // 회차가 종료됐거나 보스 등장 연출 중에는 일반 적 생성을 멈춘다.
        if (_stageController == null || 
            !_stageController.CanSpawnNormalEnemies)
        {
            return;
        }

        // 보스가 있어도 일반 적의 상한은 그대로 계산한다.
        if (Time.time < _nextSpawnAttemptTime ||
            !_enemies.CanAddNormal(_stageSpawnerEnemyCount))
        {
            return;
        }

        // 현재부터 0.5초 후에 다시 생성 딜레이
        _nextSpawnAttemptTime = Time.time + 0.5f;
        Spawn();
    }

    // 생성 가능한 위치를 확보한 후 일반 적을 생성한다.
    private void Spawn()
    {
        // 등록된 적 프리팹이 없으면 생성을 진행하지 않는다.
        if (_enemyPrefabs == null ||
            _enemyPrefabs.Length == 0)
        {
            return;
        }

        // 유효한 위치를 찾지 못하면 다음 생성 주기까지 기다린다.
        if (!TryGetSpawnPosition(_playerSafeDistance, _maxSpawnDistance, out Vector3 position))
        {
            return;
        }

        // 기존 크기와 속성 조합에 따라 적을 선택한다.
        EnemySize size =
            (EnemySize)Random.Range(0, (int)EnemySize.Max);

        Element element =
            (Element)Random.Range(0, (int)Element.Max);

        Enemy prefab = FindEnemyPrefab(size, element);

        // 해당 조합의 프리팹이 없으면 이번 생성을 취소한다.
        if (prefab == null)
        {
            Debug.LogWarning(
                $"등록되지 않은 적 조합: {size} / {element}");
            return;
        }

        Enemy enemy = Instantiate(
            prefab,
            position,
            Quaternion.identity,
            _enemyParent);

        enemy.Initialize(_player, _stageController);

        _enemies.Add(enemy);
    }

    // 플레이어 주변 minimum~maximum 거리에서 월드 위치 position을 찾는다.
    // 보스만 grid를 전달한다. 탐색 직전에 Inspector의 현재 설정을 읽는다.
    private bool TryGetSpawnPosition(float minimum, float maximum,
        out Vector3 position, EnemyNavigationGrid grid = null)
    {
        var points = new SpawnPoint(_stage, _stageSize, _stageScenery, _spawnCamera,
            _edgePadding, _treeSafeDistance, _viewportPadding, _maxSpawnAttempts);
        return points.TryFind(_player, minimum, maximum, out position, grid);
    }

    // 월드 좌표 position에서 가장 가까운 생존 적을 찾는다. 동률이면 먼저 등록된 적을 고른다.
    public Enemy FindNearestEnemy(Vector2 position)
    {
        return EnemySearch.FindNearest(SpawnedEnemies, position);
    }

    // 매개변수로 받은 size하고 element를 가지고 생성하는 함수
    private Enemy FindEnemyPrefab(
        EnemySize size, 
        Element element)
    {
        foreach (Enemy prefab in _enemyPrefabs)
        {
            if (prefab == null)
            {
                continue;
            }

            if (prefab.EnemyState.Size == size &&
                prefab.EnemyState.Element == element)
            {
                return prefab;
            }
        }

        return null;
    }

    // 전투 번호를 먼저 바꿔 이전 스킬을 중단하고 적과 생성 대기 시간을 초기화한다.
    public void ClearEnemies()
    {
        CombatVersion++;
        _enemies.Clear();
        _nextSpawnAttemptTime = 0f;
        _nextBossAttemptTime = 0f;
    }

    // 생성 위치와 도약에 같은 장애물 정보를 사용하고, 성공하면 초기화된 boss를 반환한다.
    public bool TrySpawnBoss(out Enemy boss)
    {
        boss = null;
        _enemies.RemoveDestroyed();

        // 일반 적이 가득 차도 예약된 보스 한 자리는 사용할 수 있다.
        if (!_enemies.CanAddBoss(_stageSpawnerEnemyCount))
        {
            return false;
        }

        // 생성 준비가 안 됐거나 재시도 대기 중이면 기존 전투를 유지한다.
        if (_bossPrefab == null || _player == null || _stageScenery == null ||
            _stage == null || _stageController == null || Time.time < _nextBossAttemptTime ||
            !_bossPrefab.TryGetComponent(out BoxCollider2D body) ||
            !_bossPrefab.TryGetComponent(out IEnemyNavigationReceiver _))
        {
            return false;
        }

        _bossGrid.Rebuild(_stage, _stageSize, body, _enemyParent, _stageScenery.TreeColliders);
        float minimum = Mathf.Max(_playerSafeDistance, _bossMinDistance);
        float maximum = Mathf.Max(minimum, _bossMaxDistance);

        // 모든 후보가 겹치면 일반 적을 유지하고 매 프레임 탐색하지 않도록 한다.
        if (!TryGetSpawnPosition(minimum, maximum, out Vector3 spawnPosition, _bossGrid))
        {
            _nextBossAttemptTime = Time.time + 0.5f;
            return false;
        }

        boss = Instantiate(_bossPrefab, spawnPosition, Quaternion.identity, _enemyParent);
        boss.Initialize(_player, _stageController);
        boss.GetComponent<IEnemyNavigationReceiver>().SetNavigation(new EnemyPathfinder(_bossGrid));
        _enemies.AddBoss(boss);
        return true;
    }
}