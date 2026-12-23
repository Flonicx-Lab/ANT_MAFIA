using System.Collections.Generic;
using UnityEngine;

// 개미 한 마리가 앞으로 걸을 꺾인 길이다. 앞쪽 몇 점은 모일 자리가 바뀌어도 남긴다.
public class AntRoute
{
    private const float FrontDetourY = -0.25f;
    private const float CornerCut = 0.8f;

    private int _keptCount;

    public List<Vector2> Points { get; } = new();

    public void Clear()
    {
        Points.Clear();
        _keptCount = 0;
    }

    public void KeepSoFar() => _keptCount = Points.Count;

    public void TrimToKept() => Points.RemoveRange(_keptCount, Points.Count - _keptCount);

    public Vector2 FindEnd(Vector2 from) => Points.Count > 0 ? Points[^1] : from;

    // 장물 오른쪽 자리는 장물 앞을 돌아서 드나든다.
    public void AddFrontDetour(Vector2 loot, float halfWidth, bool isToRight)
    {
        var left = new Vector2(-halfWidth - 0.5f, FrontDetourY);
        var right = new Vector2(halfWidth + 0.2f, FrontDetourY);
        Points.Add(loot + (isToRight ? left : right));
        Points.Add(loot + (isToRight ? right : left));
    }

    public float CalculateLength(Vector2 from)
    {
        float length = 0f;

        foreach (Vector2 point in Points)
        {
            length += Vector2.Distance(from, point);
            from = point;
        }

        return length;
    }

    // 걷지 않고 distance만큼 앞의 자리만 본다. 길이 그보다 짧으면 끝이다.
    public Vector2 FindAhead(Vector2 from, float distance)
    {
        foreach (Vector2 point in Points)
        {
            float length = Vector2.Distance(from, point);

            if (length > distance)
            {
                return Vector2.MoveTowards(from, point, distance);
            }

            distance -= length;
            from = point;
        }

        return from;
    }

    // 꺾이는 점마다 앞뒤를 잘라 둥글게 잇는다. 길의 끝은 그대로다.
    public void RoundCorners(Vector2 from)
    {
        for (int i = 0; i < Points.Count - 1; i++)
        {
            Vector2 corner = Points[i];
            var enter = Vector2.MoveTowards(corner, from, Mathf.Min(CornerCut, Vector2.Distance(corner, from) * 0.5f));
            Vector2 next = Points[i + 1];
            var leave = Vector2.MoveTowards(corner, next, Mathf.Min(CornerCut, Vector2.Distance(corner, next) * 0.5f));
            Points[i] = enter;
            Points.Insert(i + 1, (enter + (corner * 2f) + leave) * 0.25f);
            Points.Insert(i + 2, leave);
            from = leave;
            i += 2;
        }
    }

    // 길을 따라 step만큼 간 자리를 돌려준다. direction은 마지막으로 향한 좌우이고, 좌우로 안 갔으면 0이다.
    public Vector2 Walk(Vector2 position, float step, out float direction)
    {
        direction = 0f;

        while (Points.Count > 0)
        {
            Vector2 next = Points[0];
            float distance = Vector2.Distance(position, next);

            if (Mathf.Abs(next.x - position.x) > 0.01f)
            {
                direction = next.x - position.x;
            }

            if (distance > step + 0.001f)
            {
                return Vector2.MoveTowards(position, next, step);
            }

            position = next;
            step -= distance;
            Points.RemoveAt(0);
            _keptCount = Mathf.Max(0, _keptCount - 1);
        }

        return position;
    }
}
