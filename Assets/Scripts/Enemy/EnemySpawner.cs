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

    private readonly EnemyNavigationGrid _bossGrid = new();
    private float _nextBossAttemptTime;
    private Enemy _spawnedBoss;

    private readonly List<Enemy> _enemies =
        new List<Enemy>();                     // 현재 생성된 적 목록

    private float _nextSpawnAttemptTime;       // 다음 적 생성 시도 시간

    private const int BossSlotCount = 1;
    private int TotalEnemyLimit => _stageSpawnerEnemyCount + BossSlotCount;
    private int NormalEnemyCount => _enemies.Count - (_spawnedBoss != null ? BossSlotCount : 0);

    // ? ?? ??? ? ?? ??? ???? ?? ??? ????.
    public int CombatVersion { get; private set; }

    // collider가 이번 스테이지에서 이동을 막는 나무 줄기인지 확인한다.
    public bool IsTreeTrunk(Collider2D collider)
    {
        // 트리거는 배치할 때 나무 충돌 목록에서 제외된다.
        if (collider.isTrigger || _stageScenery == null)
        {
            return false;
        }

        // trunks는 외곽과 내부 나무가 공유하는 목록이고 i는 비교할 줄기 번호다.
        IReadOnlyList<Collider2D> trunks = _stageScenery.TreeColliders;
        for (int i = 0; i < trunks.Count; i++)
        {
            if (trunks[i] == collider)
            {
                return true;
            }
        }

        return false;
    }

    public IReadOnlyList<Enemy> SpawnedEnemies =>
        _enemies;

    // 별도로 연결된 카메라가 없으면 메인 카메라를 사용한다.
    private void Awake()
    {
        // Inspector에서 지정한 카메라가 있으면 해당 참조를 유지한다.
        if (_spawnCamera == null)
        {
            _spawnCamera = Camera.main;
        }
    }

    private void Update()
    {
        _enemies.RemoveAll(enemy => enemy == null);

        // 회차가 종료됐거나 보스 등장 연출 중에는 일반 적 생성을 멈춘다.
        if (_stageController == null || 
            !_stageController.CanSpawnNormalEnemies)
        {
            return;
        }

        // 보스가 있어도 일반 적의 상한은 그대로 계산한다.
        if (NormalEnemyCount >= _stageSpawnerEnemyCount ||
            _enemies.Count >= TotalEnemyLimit ||
            Time.time < _nextSpawnAttemptTime)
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

    // 플레이어 주변에서 맵 경계와 생성 조건을 만족하는 위치를 찾는다.
    private bool TryGetSpawnPosition(float minimum, float maximum,
        out Vector3 position, EnemyNavigationGrid grid = null)
    {
        position = default;

        // 필수 참조가 없으면 이번 생성을 보류한다.
        if (_player == null ||
            _stage == null ||
            _stageScenery == null ||
            (grid == null && _spawnCamera == null))
        {
            return false;
        }

        Vector2 halfSize =
            _stageSize * 0.5f - Vector2.one * _edgePadding;

        // 생성 영역이나 거리 설정이 유효하지 않으면 탐색하지 않는다.
        if (halfSize.x <= 0f ||
            halfSize.y <= 0f ||
            maximum < minimum || maximum <= 0f ||
            (grid == null && maximum == minimum))
        {
            return false;
        }

        Vector2 playerPosition = _player.transform.position;

        float minimumSquared = minimum * minimum;
        float maximumSquared = maximum * maximum;
        float bestRemaining = float.PositiveInfinity;

        for (int attempt = 0; attempt < _maxSpawnAttempts; attempt++)
        {
            // 원형 영역에서 면적에 고르게 분포하는 후보를 계산한다.
            float angle = Random.Range(0f, Mathf.PI * 2f);

            float distance = Mathf.Sqrt(
                Random.Range(minimumSquared, maximumSquared));

            Vector2 direction = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle));

            Vector2 candidate = playerPosition + direction * distance;

            Vector3 worldPosition = new Vector3(
                candidate.x,
                candidate.y,
                _stage.position.z);

            // 맵의 실제 배율을 반영해 로컬 좌표로 경계를 검사한다.
            Vector3 localPosition =
                _stage.InverseTransformPoint(worldPosition);

            // 맵 경계를 벗어난 후보는 제외한다.
            if (Mathf.Abs(localPosition.x) > halfSize.x ||
                Mathf.Abs(localPosition.y) > halfSize.y)
            {
                continue;
            }

            // 일반 적은 기존 화면 밖 조건을 사용하고 보스는 등장 줌으로 보여준다.
            if (grid == null && IsInsideCamera(worldPosition))
            {
                continue;
            }

            // 나무와 겹치는 후보는 제외한다.
            if (_stageScenery.IsNearTree(candidate, _treeSafeDistance))
            {
                continue;
            }

            // 보스는 몸체 전체가 들어가는 후보 중 플레이어까지 길이 열린 곳을 우선한다.
            if (grid != null)
            {
                if (!grid.CanStand(candidate))
                {
                    continue;
                }

                // 직선이 막힐 때는 가장 가까이 접근할 수 있는 후보를 남긴다.
                Vector2 approach = grid.LimitTravel(candidate, playerPosition);
                float remaining = (approach - playerPosition).sqrMagnitude;
                if (remaining > 0.0001f)
                {
                    if (remaining < bestRemaining)
                    {
                        position = worldPosition;
                        bestRemaining = remaining;
                    }

                    continue;
                }
            }

            position = worldPosition;
            return true;
        }

        return !float.IsPositiveInfinity(bestRemaining);
    }

    // 플레이어 기준 가장 가까운 적을 찾는 함수
    public Enemy FindNearestEnemy(Vector2 position)
    {
        Enemy nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (Enemy enemy in _enemies)
        {
            if (enemy == null || 
                !enemy.isActiveAndEnabled ||
                enemy.IsDead)
            {
                continue;
            }

            float distance =
                ((Vector2)enemy.transform.position - position).sqrMagnitude;

            if (distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = distance;
            nearest = enemy;
        }

        return nearest;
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

    // 적 정리 함수
    public void ClearEnemies()
    {
        CombatVersion++;
        foreach(Enemy enemy in _enemies)
        {
            if(enemy == null)
            {
                continue;
            }

            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }

        _enemies.Clear();
        _spawnedBoss = null;
        _nextSpawnAttemptTime = 0f;
        _nextBossAttemptTime = 0f;
    }

    // 보스의 생성 위치와 도약에 같은 장애물 정보를 사용한다.
    public bool TrySpawnBoss(out Enemy boss)
    {
        boss = null;
        _enemies.RemoveAll(enemy => enemy == null);

        // 일반 적이 가득 차도 예약된 보스 한 자리는 사용할 수 있다.
        if (_spawnedBoss != null || _enemies.Count >= TotalEnemyLimit)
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
        _enemies.Add(boss);
        _spawnedBoss = boss;
        return true;
    }

    // 생성 후보가 카메라 화면과 여유 영역 안에 있는지 확인한다.
    private bool IsInsideCamera(Vector3 position)
    {
        Vector3 viewport =
            _spawnCamera.WorldToViewportPoint(position);

        return viewport.z > 0f &&
               viewport.x >= -_viewportPadding &&
               viewport.x <= 1f + _viewportPadding &&
               viewport.y >= -_viewportPadding &&
               viewport.y <= 1f + _viewportPadding;
    }
}