using System;
using System.Collections.Generic;
using UnityEngine;

// 직선이 막힌 도약에서만 A*로 우회하고 도약 사이에는 경로를 재사용한다.
internal sealed class EnemyPathfinder : IEnemyNavigation
{
    private const int SearchLimit = 4096;    // 막힌 목적지 한 번에 확인할 최대 격자 수

    private readonly EnemyNavigationGrid _grid;
    private readonly List<int> _route = new();
    private Queue<(int index, int cost)> _current = new();
    private Queue<(int index, int cost)> _later = new();
    private int[] _parent = Array.Empty<int>();
    private int[] _cost = Array.Empty<int>();
    private int _goal = -1;

    // 같은 크기의 적이 사용하는 장애물 정보를 받는다.
    public EnemyPathfinder(EnemyNavigationGrid grid)
    {
        _grid = grid;
    }

    // 실제 도약 끝점도 경로 탐색과 같은 몸체 기준으로 자른다.
    public Vector2 LimitTravel(Vector2 start, Vector2 target) =>
        _grid.LimitTravel(start, target);

    // 직선으로 도달할 수 있으면 격자 탐색을 생략한다.
    public Vector2 GetWaypoint(Vector2 start, Vector2 target)
    {
        Vector2 direct = LimitTravel(start, target);
        if ((direct - target).sqrMagnitude < 0.000001f)
        {
            _route.Clear();
            return target;
        }

        // 같은 목표를 향하고 이전 경로가 여전히 보이면 그대로 사용한다.
        int goal = _grid.Index(target);
        if (goal == _goal && TryShortcut(start, out Vector2 waypoint))
        {
            return waypoint;
        }

        _goal = goal;
        _route.Clear();
        int first = FindStart(start);
        if (first >= 0)
        {
            Search(first, goal, target);
        }

        // 좁은 구석에 들어가 격자가 없으면 실제로 접근 가능한 지점까지만 이동한다.
        return TryShortcut(start, out waypoint) ? waypoint : direct;
    }

    // 넉백 직후나 격자 사이에서도 몸체가 이동 가능한 가장 가까운 출발점을 찾는다.
    private int FindStart(Vector2 start)
    {
        int center = _grid.Index(start);
        int cx = center % _grid.Width;
        int cy = center / _grid.Width;
        int best = -1;
        float distance = float.MaxValue;
        for (int y = cy - 1; y <= cy + 1; y++)
        {
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                // 막혔거나 현재 후보보다 먼 점은 제외한다.
                if (!_grid.IsOpen(x, y))
                {
                    continue;
                }

                int index = y * _grid.Width + x;
                Vector2 point = _grid.Position(index);
                float squared = (point - start).sqrMagnitude;
                if (squared < distance && (LimitTravel(start, point) - point).sqrMagnitude < 0.000001f)
                {
                    best = index;
                    distance = squared;
                }
            }
        }

        return best;
    }

    // 목표부터 역순으로 저장한 경로에서 한 번에 직진할 수 있는 가장 먼 점을 택한다.
    private bool TryShortcut(Vector2 start, out Vector2 waypoint)
    {
        for (int i = 0; i < _route.Count; i++)
        {
            Vector2 point = _grid.Position(_route[i]);
            // 이미 도착한 점을 다시 향하지 않는다.
            if ((point - start).sqrMagnitude < 0.0001f)
            {
                _route.RemoveRange(i, _route.Count - i);
                break;
            }

            // 모서리를 잘라 지나갈 수 없는 경우 더 가까운 점을 검사한다.
            if ((LimitTravel(start, point) - point).sqrMagnitude < 0.000001f)
            {
                _route.RemoveRange(i + 1, _route.Count - i - 1);
                waypoint = point;
                return true;
            }
        }

        waypoint = default;
        return false;
    }

    // 4방향 단위 비용과 맨해튼 거리로 탐색하고 도달할 수 없는 목표에는 가장 가까이 접근한다.
    private void Search(int first, int goal, Vector2 target)
    {
        // 탐색 배열은 최초 우회 또는 맵 확대 시에만 확보한다.
        if (_cost.Length < _grid.Count)
        {
            _parent = new int[_grid.Count];
            _cost = new int[_grid.Count];
        }

        Array.Fill(_cost, int.MaxValue);
        _current.Clear();
        _later.Clear();
        _current.Enqueue((first, 0));
        _cost[first] = 0;
        _parent[first] = -1;
        int closest = first;
        float distance = (_grid.Position(first) - target).sqrMagnitude;

        for (int step = 0; step < SearchLimit; step++)
        {
            // 한 칸 이동할 때 예상 총비용은 그대로이거나 2 증가한다.
            // 같은 우선순위의 후보를 모두 처리한 뒤 다음 큐를 사용한다.
            if (_current.Count == 0)
            {
                (_current, _later) = (_later, _current);
                if (_current.Count == 0)
                {
                    break;
                }
            }

            (int index, int cost) = _current.Dequeue();
            // 더 짧은 경로로 이미 갱신된 후보는 중복 확장하지 않는다.
            if (_cost[index] != cost)
            {
                continue;
            }

            float squared = (_grid.Position(index) - target).sqrMagnitude;
            if (squared < distance)
            {
                closest = index;
                distance = squared;
            }

            // 벽이나 뿌리 때문에 플레이어 중심까지 갈 수 없는 경우 근접 지점에서 멈춘다.
            if (index == goal || distance < 0.25f)
            {
                break;
            }

            int x = index % _grid.Width;
            int y = index / _grid.Width;
            int gx = goal % _grid.Width;
            int gy = goal / _grid.Width;
            Visit(index, x - 1, y, x > gx);
            Visit(index, x + 1, y, x < gx);
            Visit(index, x, y - 1, y > gy);
            Visit(index, x, y + 1, y < gy);
        }

        // 출발점만 남았다면 격자 중앙으로 되돌아가는 왕복을 피한다.
        if (closest == first)
        {
            return;
        }

        for (int index = closest; index >= 0; index = _parent[index])
        {
            _route.Add(index);
        }
    }

    // 기존 경로보다 저렴하게 도달하는 이웃만 큐에 추가한다.
    private void Visit(int from, int x, int y, bool towardGoal)
    {
        if (!_grid.IsOpen(x, y))
        {
            return;
        }

        int next = y * _grid.Width + x;
        int cost = _cost[from] + 1;
        if (cost >= _cost[next])
        {
            return;
        }

        _cost[next] = cost;
        _parent[next] = from;
        (towardGoal ? _current : _later).Enqueue((next, cost));
    }
}
