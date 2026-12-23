using System.Collections.Generic;
using UnityEngine;

// 달 부하 하나가 다음 자리로 옮겨 가는 길이다. 땅과 다리를 벗어나지 않고, 파리와 달 위로 뛰는 몸만 곧장 간다.
public class HenchmanRoute
{
    private readonly List<Vector2> _points = new();
    private float _totalSeconds;
    private float _elapsed;
    private float _arcHeight;

    public bool IsMoving => _elapsed < _totalSeconds;

    // 0이면 떠난 자리고 1이면 다 왔다.
    public float Ratio => IsMoving ? _elapsed / _totalSeconds : 1f;

    // curve가 null이면 허공을 곧장 난다.
    public void Begin(Vector2 from, Vector2 goal, BridgeCurve curve)
    {
        _points.Clear();
        _points.Add(from);

        if (curve != null)
        {
            curve.AddRoute(_points, from, goal);
        }

        _points.Add(goal);
        _elapsed = 0f;
    }

    public void SetPace(float totalSeconds, float arcHeight)
    {
        _totalSeconds = totalSeconds;
        _arcHeight = arcHeight;
    }

    // goal은 옮겨 가는 동안에도 움직일 수 있는 마지막 자리다.
    public Vector2 Advance(Vector2 goal, float deltaSeconds)
    {
        _elapsed += deltaSeconds;
        float ratio = Ratio;
        Vector2 drift = goal - _points[^1];
        float arc = _arcHeight * Mathf.Sin(ratio * Mathf.PI);

        return FindPoint(Mathf.SmoothStep(0f, 1f, ratio)) + (drift * ratio) + (Vector2.up * arc);
    }

    private Vector2 FindPoint(float ratio)
    {
        float left = MeasureLength() * ratio;

        for (int i = 1; i < _points.Count; i++)
        {
            float length = Vector2.Distance(_points[i - 1], _points[i]);

            if (left <= length)
            {
                return Vector2.MoveTowards(_points[i - 1], _points[i], left);
            }

            left -= length;
        }

        return _points[^1];
    }

    private float MeasureLength()
    {
        float length = 0f;

        for (int i = 1; i < _points.Count; i++)
        {
            length += Vector2.Distance(_points[i - 1], _points[i]);
        }

        return length;
    }
}
