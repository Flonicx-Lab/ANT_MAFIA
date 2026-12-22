using System.Collections.Generic;
using UnityEngine;

// 개미 한 마리가 앞으로 걸을 꺾인 길이다. 앞쪽 몇 점은 모일 자리가 바뀌어도 남긴다.
public class AntRoute
{
    private const float FrontDetourY = -0.25f;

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
