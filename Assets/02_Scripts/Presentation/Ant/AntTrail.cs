using System.Collections.Generic;
using UnityEngine;

// 구멍에서 나온 큰 길의 갈림목과 줄 폭을 정하고, 개미끼리 겹치지 않게 비켜 세운다.
public class AntTrail
{
    private const int TwoFileCount = 8; // 이보다 많이 걸으면 줄마다 두 마리 폭이다
    private const int ThreeFileCount = 20;
    private const float LaneOffset = 0.26f; // 길 가운데부터 가는 줄, 오는 줄까지다
    private const float FileGap = 0.42f;
    private const float PackedFileGap = 0.18f; // 꿀길 위에서는 좁은 꿀을 벗어나지 않게 붙어 걷는다
    private const float ForkRatio = 0.6f; // 구멍에서 장물들까지의 거리 가운데 큰 길이 차지하는 몫이다
    private const float MaxDetourRatio = 1.3f;
    private const float BodyWidth = 0.85f;
    private const float BodyHeight = 0.46f;
    private const float MaxDodge = 0.9f;
    private const float PushSpeed = 3f;
    private const float ReturnSpeed = 0.7f;

    private Vector2 _start;
    private Vector2 _fork;
    private int _fileCount = 1;
    private float _fileGap = FileGap;

    public Vector2 Start => _start;
    public Vector2 Fork => _fork;

    // 길 가운데부터 가장 바깥 줄까지다.
    public float HalfWidth => LaneOffset + (_fileGap * (_fileCount - 1));

    public void Shape(Vector2 start, IReadOnlyList<LootBiteView> loots, IReadOnlyList<HeistAntView> ants)
    {
        _start = start;
        Vector2 sum = Vector2.zero;

        foreach (LootBiteView loot in loots)
        {
            sum += loot.GroundPoint - start;
        }

        _fork = loots.Count > 0 ? start + (sum / loots.Count * ForkRatio) : start;
        int walkerCount = 0;

        foreach (HeistAntView ant in ants)
        {
            walkerCount += ant.IsWalking ? 1 : 0;
        }

        _fileCount = walkerCount > ThreeFileCount ? 3 : walkerCount > TwoFileCount ? 2 : 1;
    }

    public void Pack() => _fileGap = PackedFileGap;

    // 큰 길로 가면 너무 돌아가는 장물은 곧장 오간다.
    public bool IsOnTheWay(Vector2 near, Vector2 far)
    {
        float viaFork = Vector2.Distance(near, _fork) + Vector2.Distance(_fork, far);

        return viaFork < Vector2.Distance(near, far) * MaxDetourRatio;
    }

    // 가는 쪽의 오른편으로 걸어서, 마주 오는 줄과 저절로 나뉜다.
    public void AddOutbound(List<Vector2> path, Vector2 from, Vector2 goal, int lane)
    {
        if (!IsOnTheWay(from, goal))
        {
            return;
        }

        Vector2 side = FindSide(_fork - _start, lane);
        path.Add(_start + side);
        path.Add(_fork + side);
    }

    // 설 자리가 갈림목보다 바깥이면 갈림목까지 들어갔다 되돌아 나오게 되므로 곧장 간다.
    public void AddInbound(List<Vector2> path, Vector2 from, Vector2 goal, int lane)
    {
        bool isForkCloser = Vector2.Distance(_fork, _start) <= Vector2.Distance(goal, _start);

        if (!isForkCloser && IsOnTheWay(goal, from))
        {
            path.Add(_fork + FindSide(_start - _fork, lane));
        }
    }

    // 겹친 두 몸은 덜 겹친 축으로 민다. 나란하면 옆으로 비키고, 앞뒤로 붙으면 간격이 벌어진다.
    public void Separate(IReadOnlyList<HeistAntView> ants, float deltaSeconds)
    {
        foreach (HeistAntView ant in ants)
        {
            ant.Dodge = Vector2.MoveTowards(ant.Dodge, Vector2.zero, ReturnSpeed * deltaSeconds);
        }

        for (int i = 0; i < ants.Count; i++)
        {
            for (int j = i + 1; j < ants.Count; j++)
            {
                Push(ants[i], ants[j], PushSpeed * deltaSeconds);
            }
        }

        foreach (HeistAntView ant in ants)
        {
            var limited = Vector2.ClampMagnitude(ant.Dodge, FindDodgeLimit(ant));
            ant.Dodge = Vector2.MoveTowards(ant.Dodge, limited, PushSpeed * deltaSeconds);
        }
    }

    // 다른 개미에게 자리를 내주는 정도다. 다리 위에 있거나 깨물거나 놓거나 드는 개미는 움직이지 않고, 서 있는 개미는 덜 비킨다.
    private static float FindGiveRatio(HeistAntView ant)
    {
        bool isBusy = ant.IsOnBridge || ant.IsDropping || ant.Ant.State == AntState.Lifting
            || (ant.IsBiting && ant.RemainingLength <= 0f);

        if (isBusy)
        {
            return 0f;
        }

        return ant.RemainingLength > 0f ? 1f : 0.15f;
    }

    // 도착할 곳에 가까울수록 조금만 비켜서 제자리에 정확히 닿는다.
    private static float FindDodgeLimit(HeistAntView ant)
    {
        if (FindGiveRatio(ant) == 0f)
        {
            return 0f;
        }

        return ant.RemainingLength > 0f ? Mathf.Min(MaxDodge, ant.RemainingLength) : MaxDodge * 0.3f;
    }

    private Vector2 FindSide(Vector2 direction, int lane)
    {
        Vector2 right = new Vector2(direction.y, -direction.x).normalized;

        return right * (LaneOffset + (_fileGap * (lane % _fileCount)));
    }

    private static void Push(HeistAntView first, HeistAntView second, float maxStep)
    {
        // 나는 개미는 걷는 개미 위를 지난다.
        if (first.IsFlying || second.IsFlying)
        {
            return;
        }

        Vector2 gap = second.Foot + second.Dodge - first.Foot - first.Dodge;
        float bodyRatio = Mathf.Max(first.BodyRatio, second.BodyRatio);
        float overlapX = (BodyWidth * bodyRatio) - Mathf.Abs(gap.x);
        float overlapY = (BodyHeight * bodyRatio) - Mathf.Abs(gap.y);

        if (overlapX <= 0f || overlapY <= 0f)
        {
            return;
        }

        float firstGive = FindGiveRatio(first);
        float totalGive = firstGive + FindGiveRatio(second);

        if (totalGive <= 0f)
        {
            return;
        }

        Vector2 push = overlapX / BodyWidth < overlapY / BodyHeight
            ? new Vector2(gap.x < 0f ? -overlapX : overlapX, 0f)
            : new Vector2(0f, gap.y < 0f ? -overlapY : overlapY);
        push = Vector2.ClampMagnitude(push, maxStep);
        first.Dodge -= push * (firstGive / totalGive);
        second.Dodge += push * (1f - (firstGive / totalGive));
    }
}
