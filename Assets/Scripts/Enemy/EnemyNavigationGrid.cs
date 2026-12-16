using System;
using System.Collections.Generic;
using UnityEngine;

// 회전하지 않는 적의 중심이 이동할 수 있는 범위를 월드 좌표로 저장한다.
internal sealed class EnemyNavigationGrid
{
    private const float Clearance = 0.05f;   // 물리 접촉 전 확보할 여유 거리
    private const float Spacing = 0.4f;      // 인접한 탐색 지점 간 월드 거리

    private readonly List<Bounds> _obstacles = new();
    private bool[] _blocked = Array.Empty<bool>();
    private Rect _area;

    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Count => Width * Height;

    // 생성할 프리팹의 몸체와 부모 배율을 반영해 스테이지마다 한 번 갱신한다.
    public void Rebuild(Transform stage, Vector2 stageSize, BoxCollider2D body,
        Transform parent, IReadOnlyList<Collider2D> trees)
    {
        Vector2 scale = body.transform.localScale;
        // 부모가 있으면 실제 생성 후 크기에 맞춘다.
        if (parent != null)
        {
            scale = Vector2.Scale(scale, parent.lossyScale);
        }

        Vector2 offset = Vector2.Scale(body.offset, scale);
        Vector2 size = Vector2.Scale(body.size, scale);
        Vector2 half = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y)) * 0.5f
            + Vector2.one * (body.edgeRadius + Clearance);

        // 현재 초원과 경계 벽은 월드 축에 평행하다.
        Vector2 map = Vector2.Scale(stageSize, stage.lossyScale);
        Vector2 center = (Vector2)stage.position - offset;
        _area = new Rect(center - map * 0.5f + half, map - half * 2f);
        Width = Mathf.Max(0, Mathf.FloorToInt(_area.width / Spacing) + 1);
        Height = Mathf.Max(0, Mathf.FloorToInt(_area.height / Spacing) + 1);

        // 이전 스테이지의 배열을 재사용하고 나무 배치만 교체한다.
        if (_blocked.Length < Count)
        {
            _blocked = new bool[Count];
        }

        Array.Clear(_blocked, 0, Count);
        _obstacles.Clear();
        for (int i = 0; i < trees.Count; i++)
        {
            Collider2D tree = trees[i];
            // 비활성화된 뿌리는 이동을 막지 않는다.
            if (tree == null || !tree.isActiveAndEnabled)
            {
                continue;
            }

            Bounds bounds = tree.bounds;
            Vector2 middle = (Vector2)bounds.center - offset;
            Vector2 extent = (Vector2)bounds.extents + half;
            _obstacles.Add(new Bounds(middle, new Vector3(extent.x * 2f, extent.y * 2f, 1f)));

            // 나무마다 적 몸체만큼 넓힌 영역 안의 격자점만 막는다.
            Vector2 min = (middle - extent - _area.min) / Spacing;
            Vector2 max = (middle + extent - _area.min) / Spacing;
            int left = Mathf.Max(0, Mathf.CeilToInt(min.x));
            int right = Mathf.Min(Width - 1, Mathf.FloorToInt(max.x));
            int bottom = Mathf.Max(0, Mathf.CeilToInt(min.y));
            int top = Mathf.Min(Height - 1, Mathf.FloorToInt(max.y));
            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    _blocked[y * Width + x] = true;
                }
            }
        }
    }

    // 격자 사이에 있는 생성 후보도 실제 몸체 전체가 들어가는지 확인한다.
    public bool CanStand(Vector2 point)
    {
        // 몸체가 벽을 넘으면 나무 검사를 생략한다.
        if (Count == 0 || !_area.Contains(point))
        {
            return false;
        }

        foreach (Bounds obstacle in _obstacles)
        {
            // 뿌리와 조금이라도 겹치는 후보는 버린다.
            if (obstacle.Contains(point))
            {
                return false;
            }
        }

        return true;
    }

    // 벽과 나무를 통과하지 않도록 직선 이동의 끝을 제한한다.
    public Vector2 LimitTravel(Vector2 start, Vector2 target)
    {
        Vector2 end = Vector2.Max(_area.min, Vector2.Min(_area.max, target));
        Vector2 delta = end - start;
        float length = delta.magnitude;
        // 도착한 상태에서는 방향을 정규화하지 않는다.
        if (length < 0.0001f)
        {
            return start;
        }

        Ray ray = new Ray(start, delta / length);
        Vector2 min = Vector2.Min(start, end);
        Vector2 max = Vector2.Max(start, end);
        foreach (Bounds obstacle in _obstacles)
        {
            // 도약 구간에서 멀리 떨어진 나무는 정밀 교차 검사를 생략한다.
            Vector3 low = obstacle.min;
            Vector3 high = obstacle.max;
            if (high.x < min.x || low.x > max.x || high.y < min.y || low.y > max.y)
            {
                continue;
            }

            // 넉백으로 여유 영역에 들어간 경우 가까운 바깥쪽으로 빠져나갈 수 있게 한다.
            if (obstacle.Contains(start))
            {
                Vector2 relative = start - (Vector2)obstacle.center;
                bool nearSide = obstacle.extents.x - Mathf.Abs(relative.x)
                    < obstacle.extents.y - Mathf.Abs(relative.y);
                float outward = nearSide ? relative.x * delta.x : relative.y * delta.y;
                if (outward < 0f)
                {
                    return start;
                }

                continue;
            }

            // 가장 가까운 장애물 직전까지의 거리만 남긴다.
            if (obstacle.IntersectRay(ray, out float hit) && hit <= length)
            {
                length = Mathf.Max(0f, hit - 0.001f);
            }
        }

        return start + (Vector2)ray.direction * length;
    }

    // 월드 좌표에 가장 가까운 격자 번호를 반환한다.
    public int Index(Vector2 point)
    {
        Vector2 cell = (point - _area.min) / Spacing;
        return Mathf.Clamp(Mathf.RoundToInt(cell.x), 0, Width - 1)
            + Mathf.Clamp(Mathf.RoundToInt(cell.y), 0, Height - 1) * Width;
    }

    // 격자 번호를 도약에 사용할 월드 좌표로 바꾼다.
    public Vector2 Position(int index) =>
        _area.min + new Vector2(index % Width, index / Width) * Spacing;

    // 격자 바깥은 항상 막힌 영역으로 처리한다.
    public bool IsOpen(int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < Height && !_blocked[y * Width + x];
}
