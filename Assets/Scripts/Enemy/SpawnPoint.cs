using UnityEngine;

// 생성 직전의 Inspector 설정으로 위치를 찾는다. 시도 사이에 참조나 수치를 캐시하지 않는다.
internal readonly struct SpawnPoint
{
    private readonly Transform _stage; // 맵 경계의 로컬 좌표 기준
    private readonly Vector2 _stageSize; // 맵의 로컬 가로와 세로
    private readonly StageScenery _stageScenery; // 나무 위치 조회 대상
    private readonly Camera _spawnCamera; // 일반 적이 화면 밖인지 검사할 카메라
    private readonly float _edgePadding; // 맵 안쪽 여백(로컬 단위)
    private readonly float _treeSafeDistance; // 나무 중심과의 최소 월드 거리
    private readonly float _viewportPadding; // 화면 바깥으로 확장할 뷰포트 비율
    private readonly int _maxSpawnAttempts; // 한 번에 추첨할 후보 수 상한

    // stage와 size는 맵 경계, scenery와 camera는 장애물과 화면 판정에 사용한다.
    // edgePadding, treeDistance, viewportPadding은 각각 경계·나무·화면 여백이며 attempts는 시도 상한이다.
    public SpawnPoint(Transform stage, Vector2 size, StageScenery scenery, Camera camera,
        float edgePadding, float treeDistance, float viewportPadding, int attempts)
    {
        _stage = stage;
        _stageSize = size;
        _stageScenery = scenery;
        _spawnCamera = camera;
        _edgePadding = edgePadding;
        _treeSafeDistance = treeDistance;
        _viewportPadding = viewportPadding;
        _maxSpawnAttempts = attempts;
    }

    // player로부터 minimum~maximum 월드 거리에서 생성 가능한 position을 찾는다.
    // grid가 있는 보스만 화면 안을 허용하고 몸체 배치와 접근 경로를 검사한다.
    public bool TryFind(GameObject player, float minimum, float maximum,
        out Vector3 position, EnemyNavigationGrid grid = null)
    {
        position = default;

        // 필수 참조가 없으면 이번 생성을 보류한다.
        if (player == null ||
            _stage == null ||
            _stageScenery == null ||
            (grid == null && _spawnCamera == null))
        {
            return false;
        }

        // halfSize는 가장자리 여백을 제외한 로컬 좌표의 반폭과 반높이다.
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

        // playerPosition은 시도 전체에 공통인 플레이어의 월드 좌표다.
        Vector2 playerPosition = player.transform.position;

        // minimumSquared와 maximumSquared는 면적 추첨에 사용할 거리 제곱의 양 끝값이다.
        float minimumSquared = minimum * minimum;
        float maximumSquared = maximum * maximum;
        float bestRemaining = float.PositiveInfinity; // 보스가 직선으로 접근한 뒤의 최소 거리 제곱, 무한대는 후보 없음

        // attempt는 이번 요청에서 검사한 후보 수다.
        for (int attempt = 0; attempt < _maxSpawnAttempts; attempt++)
        {
            // angle은 라디안 방향, distance는 면적에 고르게 분포하도록 뽑은 월드 거리다.
            float angle = Random.Range(0f, Mathf.PI * 2f);

            float distance = Mathf.Sqrt(
                Random.Range(minimumSquared, maximumSquared));

            // direction으로 이동한 평면 후보 candidate에 맵의 깊이를 더해 worldPosition을 만든다.
            Vector2 direction = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle));

            Vector2 candidate = playerPosition + direction * distance;

            Vector3 worldPosition = new Vector3(
                candidate.x,
                candidate.y,
                _stage.position.z);

            // localPosition은 맵의 배율을 반영한 경계 검사 좌표다.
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

                // 직선 접근점 approach에서 플레이어까지의 거리 제곱 remaining이 가장 작은 후보를 남긴다.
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

    // 생성 후보 position이 카메라 화면과 여유 영역 안에 있는지 확인한다.
    private bool IsInsideCamera(Vector3 position)
    {
        // viewport의 x, y는 화면 비율이고 z는 카메라 앞뒤를 구분하는 깊이다.
        Vector3 viewport =
            _spawnCamera.WorldToViewportPoint(position);

        return viewport.z > 0f &&
               viewport.x >= -_viewportPadding &&
               viewport.x <= 1f + _viewportPadding &&
               viewport.y >= -_viewportPadding &&
               viewport.y <= 1f + _viewportPadding;
    }
}
