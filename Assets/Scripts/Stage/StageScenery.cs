using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// 스테이지에 들어갈 때 지정된 후보 지점에 장식 프리팹을 다시 배치한다.
public class StageScenery : MonoBehaviour
{
    [Serializable]
    private class SceneryGroup
    {
        public GameObject[] Prefabs;                            // 생성할 오브젝트 후보
        public Transform[] SpawnPoints;                         // 생성할 오브젝트 위치
        public Vector2 ScaleRange = new Vector2(0.9f, 1.1f);    // Prefab원래 크기에 곱할 최소. 최대 배율 사이즈
    }

    [SerializeField]
    private Transform _sceneryRoot;

    [SerializeField, Header("외곽 나무")]
    private SceneryGroup _boundaryTrees;

    [SerializeField, Header("내부 나무")]
    private SceneryGroup _trees;

    // 내부 나무에만 적용하는 최소·최대 생성 수량
    [SerializeField]
    private Vector2Int _treeCountRange = new Vector2Int(6, 10);

    [SerializeField, Header("풀숲")]
    private SceneryGroup _bushes;

    [SerializeField]
    private Vector2Int _bushCountRange = new Vector2Int(3, 4);

    [SerializeField, Header("꽃풀숲")]
    private SceneryGroup _flowerBushes;

    [SerializeField]
    private Vector2Int _flowerBushCountRange = new Vector2Int(3, 4);

    [SerializeField, Header("꽃")]
    private SceneryGroup _flowers;

    [SerializeField]
    private Vector2Int _flowerCountRange = new Vector2Int(3, 4);

    [SerializeField, Min(0f), Header("배치 변화")]
    private float _positionJitter = 0.15f;

    [SerializeField, Min(0f)]
    private float _minimumSpacing = 0.65f;

    private readonly List<GameObject> _spawnedObjects = new List<GameObject>();

    private readonly List<Vector3> _placedPositions = new List<Vector3>();

    private readonly List<Vector2> _treePositions = new();

    private readonly List<Collider2D> _treeColliders = new();

    private readonly HashSet<Collider2D> _trunks = new(); // 구역 안에서 바위 충돌 시 줄기를 바로 찾는 색인

    // collider가 현재 구역의 외곽 또는 내부 나무 줄기인지 판정한다.
    public bool ContainsTrunk(Collider2D collider) => _trunks.Contains(collider);

    public IReadOnlyList<Collider2D> TreeColliders => _treeColliders;

    // 기존 배경을 정리하고 외곽 나무부터 순서대로 배치한다.
    public void Rebuild()
    {
        // 배경 부모가 없으면 기존 배치 상태를 유지한다.
        if (_sceneryRoot == null)
        {
            Debug.LogError("배경 부모를 연결해주세요.", this);
            return;
        }

        ClearSpawnedObjects();

        // 외곽 나무는 등록된 모든 위치에 고정 배치한다.
        SpawnBoundaryTrees();

        // 내부 오브젝트는 설정된 수량 범위에서 무작위 배치한다.
        SpawnGroup(_trees, _treeCountRange, "내부 나무");
        SpawnGroup(_bushes, _bushCountRange, "풀숲");
        SpawnGroup(_flowerBushes, _flowerBushCountRange, "꽃풀숲");
        SpawnGroup(_flowers, _flowerCountRange, "꽃");
    }

    // 외곽 나무를 등록된 모든 후보 지점에 하나씩 배치한다.
    private void SpawnBoundaryTrees()
    {
        // 외곽 나무 설정이 없으면 내부 배치만 진행한다.
        if (_boundaryTrees == null)
        {
            return;
        }

        List<GameObject> prefabs =
            GetAvailablePrefabs(_boundaryTrees.Prefabs);

        List<Transform> points =
            GetAvailablePoints(_boundaryTrees.SpawnPoints);

        // 사용할 프리팹이나 위치가 없으면 외곽 배치를 생략한다.
        if (prefabs.Count == 0 || points.Count == 0)
        {
            Debug.LogWarning("외곽 나무 설정을 확인해주세요.", this);
            return;
        }

        foreach (Transform point in points)
        {
            GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];

            SpawnScenery(_boundaryTrees, prefab, point.position);
        }
    }

    private void ClearSpawnedObjects()
    {
        foreach (GameObject scenery in _spawnedObjects)
        {
            if (scenery == null)
            {
                continue;
            }

            // Destroy가 프레임 끝에 처리되기 전에도 이전 장식은 보이지 않게 한다.
            scenery.SetActive(false);
            Destroy(scenery);
        }

        _spawnedObjects.Clear();
        _placedPositions.Clear();
        _treePositions.Clear();
        _treeColliders.Clear();
        _trunks.Clear();
    }

    private void SpawnGroup(
        SceneryGroup group, 
        Vector2Int countRange,
        string groupName)
    {
        int minimumCount = Mathf.Max(0, countRange.x);
        int maximumCount = Mathf.Max(minimumCount, countRange.y);
        int count = Random.Range(minimumCount, maximumCount + 1);

        if(count == 0)
        {
            return;
        }

        if(group == null)
        {
            Debug.LogWarning($"{groupName}: 배치 설정이 없습니다.", this);
            return;
        }

        List<GameObject> prefabs = GetAvailablePrefabs(group.Prefabs);
        List<Transform> points = GetAvailablePoints(group.SpawnPoints);

        if (prefabs.Count == 0 || points.Count == 0)
        {
            Debug.LogWarning(
                $"{groupName}: Prefab과 배치 지점을 연결해주세요.",
                this);
            return;
        }

        int placedCount = 0;

        while (placedCount < count)
        {
            // 사용할 수 있는 배치 후보가 없으면 생성을 종료한다.
            if (!TryGetPosition(points, out Vector3 position))
            {
                break;
            }

            GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];

            SpawnScenery(group, prefab, position);

            placedCount++;
        }

        if (placedCount < count)
        {
            Debug.LogWarning(
                $"{groupName}: 배치 공간이 부족해 " +
                $"{placedCount}/{count}개를 배치했습니다.",
                this);
        }
    }

    // 연결되지 않은 항목을 제외하고 사용할 Prefab을 모은다.
    private List<GameObject> GetAvailablePrefabs(GameObject[] prefabs)
    {
        List<GameObject> availablePrefabs = new List<GameObject>();


        if (prefabs == null)
        {
            return availablePrefabs;
        }

        foreach (GameObject prefab in prefabs)
        {
            if (prefab != null)
            {
                availablePrefabs.Add(prefab);
            }
        }

        return availablePrefabs;
    }

    private List<Transform> GetAvailablePoints(Transform[] points)
    {
        List<Transform> availablePoints = new List<Transform>();

        if (points == null)
        {
            return availablePoints;
        }

        foreach (Transform point in points)
        {
            if (point != null && !availablePoints.Contains(point))
            {
                availablePoints.Add(point);
            }
        }

        return availablePoints;
    }

    // 후보 지점을 무작위로 선택하고, 기존 배경과 충분히 떨어진 위치를 찾는다.
    // 검사한 후보는 목록에서 제거하므로 모든 후보를 검사하면 종료
    private bool TryGetPosition(
           List<Transform> points,
           out Vector3 position)
    {
        while (points.Count > 0)
        {
            int index = Random.Range(0, points.Count);
            Transform point = points[index];

            // 선택한 후보는 성공 여부와 관계없이 다시 사용하지 않는다.
            points.RemoveAt(index);

            Vector2 offset =
                Random.insideUnitCircle * Mathf.Max(0f, _positionJitter);

            Vector3 candidate =
                point.position + new Vector3(offset.x, offset.y, 0f);

            if (HasSpace(candidate))
            {
                position = candidate;
                return true;
            }
        }

        position = default;
        return false;
    }

    // 오브젝트 중심 사이의 거리만 검사
    // 이미지 전체가 서로 겹치지 않는다는 의미는 아님
    private bool HasSpace(Vector3 position)
    {
        float minimumDistanceSquared =
            _minimumSpacing * _minimumSpacing;

        foreach (Vector3 placedPosition in _placedPositions)
        {
            if ((position - placedPosition).sqrMagnitude
                < minimumDistanceSquared)
            {
                return false;
            }
        }

        return true;
    }

    // 배경을 생성하고 배치 간격과 나무 위치 검사에 사용할 좌표를 등록한다.
    private void SpawnScenery(
        SceneryGroup group,
        GameObject prefab,
        Vector3 position)
    {
        float minimumScale = Mathf.Max(
            0.01f,
            Mathf.Min(group.ScaleRange.x, group.ScaleRange.y));

        float maximumScale = Mathf.Max(
            minimumScale,
            Mathf.Max(group.ScaleRange.x, group.ScaleRange.y));

        GameObject scenery = Instantiate(
            prefab,
            position,
            Quaternion.identity,
            _sceneryRoot);

        float scale = Random.Range(minimumScale, maximumScale);

        scenery.transform.localScale =
            prefab.transform.localScale * scale;

        // 다음 배치 검사와 스테이지 재생성을 위해 등록한다.
        _spawnedObjects.Add(scenery);
        _placedPositions.Add(position);

        // 나무에 해당하는 경우에만 적 생성 검사에 사용할 위치를 저장한다.
        if (group == _trees || group == _boundaryTrees)
        {
            _treePositions.Add(position);

            // 실제로 이동을 막는 나무 뿌리만 경로 탐색에 전달한다.
            if (scenery.TryGetComponent(out Collider2D trunk) && !trunk.isTrigger)
            {
                _treeColliders.Add(trunk);
                _trunks.Add(trunk);
            }
        }
    }

    // 지정한 월드 좌표 주변에 나무가 있는지 확인한다.
    public bool IsNearTree(Vector2 position, float radius)
    {
        float radiusSquared = radius * radius;

        foreach (Vector2 treePosition in _treePositions)
        {
            Vector2 offset = treePosition - position;

            // 검사 반경 안에 나무가 하나라도 있으면 해당 위치를 제외한다.
            if (offset.sqrMagnitude < radiusSquared)
            {
                return true;
            }
        }

        return false;
    }
}
