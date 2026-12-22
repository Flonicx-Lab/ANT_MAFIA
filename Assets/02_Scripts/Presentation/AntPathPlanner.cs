using UnityEngine;

// 개미 한 마리가 구멍과 장물 사이를 오갈 길을 고른다. 걷는 개미는 큰 길로 돌아가고 나는 개미는 곧게 간다.
public class AntPathPlanner
{
    private readonly AntRoute _route;
    private readonly HoleView _hole;
    private readonly bool _isWinged;
    private AntTrail _trail;
    private int _lane;

    public AntPathPlanner(AntRoute route, HoleView hole, bool isWinged)
    {
        _route = route;
        _hole = hole;
        _isWinged = isWinged;
    }

    public void UseTrail(AntTrail trail, int lane)
    {
        _trail = trail;
        _lane = lane;
    }

    // 붙어 설 자리까지의 마지막 한 점은 부르는 쪽이 더한다.
    public void PlanApproach(Vector2 from, Vector2 loot, bool isRightSlot, float halfWidth)
    {
        _route.Clear();

        if (_isWinged)
        {
            return;
        }

        if (_hole.IsNear(from))
        {
            _trail.AddOutbound(_route.Points, from, loot, _lane);
            _hole.AddAround(_route.Points, _route.FindEnd(from), loot);
        }

        if (isRightSlot && from.x < loot.x)
        {
            _route.AddFrontDetour(loot, halfWidth, true);
        }
    }

    // 장물 앞을 돌아 나올 필요가 없으면 rightSlotLoot는 null이다.
    public void PlanExit(Vector2 from, Vector2? rightSlotLoot, float halfWidth)
    {
        _route.Clear();

        if (_isWinged)
        {
            return;
        }

        if (rightSlotLoot.HasValue)
        {
            _route.AddFrontDetour(rightSlotLoot.Value, halfWidth, false);
        }

        _trail.AddInbound(_route.Points, _route.FindEnd(from), _lane);
        _route.KeepSoFar();
    }

    // 모일 자리는 계속 바뀌므로 장물을 돌아 큰 길로 오는 데까지만 남기고 매번 다시 잇는다.
    public void PlanQueue(Vector2 from, int queueIndex)
    {
        _route.TrimToKept();

        if (_isWinged)
        {
            _route.Points.Add(_hole.FindQueuePoint(queueIndex));
            return;
        }

        _hole.AddQueuePath(_route.Points, _route.FindEnd(from), queueIndex);
    }
}
