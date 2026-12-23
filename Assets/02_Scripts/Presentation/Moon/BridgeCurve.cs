using System.Collections.Generic;
using UnityEngine;

// 언덕의 밑동에서 휘어 올라 달 밑을 받치는 길을, 밑동부터 잰 거리로 다룬다.
public class BridgeCurve
{
    private const int RampSteps = 24;
    private const int StepCount = 30;
    private const float RestLength = 4.2f; // 달 가운데를 지나 더 받치는 길이다. 달 오른쪽에 붙는 부하의 발까지 받친다
    private const float ClingMargin = 0.35f; // 받침을 딛은 개미를 달 겉에 선 것으로 보지 않게 한다
    private const float OnDistance = 0.6f; // 길에서 이보다 멀면 땅에 선 것이다
    private const float FootMargin = 0.08f;
    private const float LoadRadius = 3f; // 달 겉에 선 개미까지 덮는다
    private const float LaneOffset = 0.12f; // 오르는 줄과 내려오는 줄이 겹치지 않게 한다

    private readonly Vector2[] _points = new Vector2[StepCount + 1];
    private readonly float[] _distances = new float[StepCount + 1];

    public Vector2 Foot => _points[0];
    public Vector2 Top => _points[RampSteps]; // 달의 밑이 놓인 자리다
    public float LoadLength => _distances[RampSteps];
    public float Length => _distances[StepCount];

    public BridgeCurve(Vector2 foot, Vector2 bend, Vector2 top)
    {
        for (int i = 0; i <= StepCount; i++)
        {
            float ratio = Mathf.Min(1f, i / (float)RampSteps);
            float rest = Mathf.Max(0f, (i - RampSteps) / (float)(StepCount - RampSteps));
            _points[i] = Vector2.Lerp(Vector2.Lerp(foot, bend, ratio), Vector2.Lerp(bend, top, ratio), ratio)
                + (Vector2.right * (RestLength * rest));
            _distances[i] = i == 0 ? 0f : _distances[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
        }
    }

    public Vector2 FindPoint(float distance)
    {
        int step = FindStep(distance);
        float ratio = Mathf.InverseLerp(_distances[step], _distances[step + 1], distance);

        return Vector2.Lerp(_points[step], _points[step + 1], ratio);
    }

    // 밑동에서 달 쪽으로 볼 때의 기울기다.
    public float FindDegrees(float distance)
    {
        int step = FindStep(distance);
        Vector2 direction = _points[step + 1] - _points[step];

        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    // 끝을 지나 달 겉에 섰다.
    public bool IsPastTop(Vector2 point)
    {
        return point.y > Top.y + ClingMargin && Mathf.Abs(point.x - Top.x) < LoadRadius;
    }

    // 달 겉에 선 것도 땅을 떠난 것으로 본다.
    public bool IsOn(Vector2 point)
    {
        if (IsPastTop(point))
        {
            return true;
        }

        float distance = FindDistance(point);

        return distance > FootMargin && Vector2.Distance(FindPoint(distance), point) < OnDistance;
    }

    public float FindDistance(Vector2 point)
    {
        if (IsPastTop(point))
        {
            return LoadLength;
        }

        float nearest = float.PositiveInfinity;
        float found = 0f;

        for (int i = 0; i < StepCount; i++)
        {
            Vector2 step = _points[i + 1] - _points[i];
            float ratio = Mathf.Clamp01(Vector2.Dot(point - _points[i], step) / step.sqrMagnitude);
            float gap = Vector2.Distance(_points[i] + (step * ratio), point);

            if (gap < nearest)
            {
                nearest = gap;
                found = Mathf.Lerp(_distances[i], _distances[i + 1], ratio);
            }
        }

        return found;
    }

    // 땅과 다리와 달 사이를 허공을 지나지 않고 잇는다. 마지막 한 점은 부르는 쪽이 더한다.
    public void AddRoute(List<Vector2> path, Vector2 from, Vector2 goal)
    {
        bool isFromOn = IsOn(from);
        bool isGoalOn = IsOn(goal);
        float start = isFromOn ? FindDistance(from) : 0f;
        float end = isGoalOn ? FindDistance(goal) : 0f;

        // 달 겉에서 밑동으로 곧장 가면 허공을 지난다.
        if (IsPastTop(from) && end < start)
        {
            path.Add(Top);
        }

        if (!isFromOn && isGoalOn)
        {
            path.Add(Foot);
        }

        if (end > start)
        {
            AddRising(path, start, end);
        }
        else
        {
            AddFalling(path, start, end);
        }

        if (isFromOn && !isGoalOn)
        {
            path.Add(Foot);
        }
    }

    private void AddRising(List<Vector2> path, float start, float end)
    {
        for (int i = 1; i <= StepCount; i++)
        {
            if (_distances[i] > start + FootMargin && _distances[i] <= end)
            {
                path.Add(_points[i] + FindLane(i));
            }
        }
    }

    private void AddFalling(List<Vector2> path, float start, float end)
    {
        for (int i = StepCount; i > 0; i--)
        {
            if (_distances[i] < start - FootMargin && _distances[i] >= end)
            {
                path.Add(_points[i] - FindLane(i));
            }
        }
    }

    // 양 끝에서는 한 줄로 모여 땅과 달에 바로 닿는다.
    private Vector2 FindLane(int index)
    {
        Vector2 direction = (_points[index] - _points[index - 1]).normalized;
        float spread = Mathf.Sin(Mathf.Min(1f, index / (float)RampSteps) * Mathf.PI);

        return new Vector2(-direction.y, direction.x) * (LaneOffset * spread);
    }

    private int FindStep(float distance)
    {
        int step = 0;

        while (step < StepCount - 1 && _distances[step + 1] < distance)
        {
            step++;
        }

        return step;
    }
}
