using UnityEngine;

// 개미 한 마리가 구멍과 장물 사이를 오갈 길을 고른다. 걷는 개미는 큰 길로 돌아가고 나는 개미는 곧게 간다.
public class AntPathPlanner
{
    private readonly AntRoute _route;
    private readonly AntTraffic _traffic;
    private readonly bool _isWinged;
    private readonly int _lane;

    // lane은 길을 함께 쓰는 개미들 사이에서 몇 번째인지다.
    public AntPathPlanner(AntRoute route, AntTraffic traffic, int lane, bool isWinged)
    {
        _route = route;
        _traffic = traffic;
        _lane = lane;
        _isWinged = isWinged;
    }

    // 붙어 설 자리까지의 마지막 한 점은 부르는 쪽이 더한다.
    public void PlanApproach(Vector2 from, LootBiteView spot, bool isRightSlot)
    {
        _route.Clear();
        Vector2 loot = spot.transform.position;

        if (_isWinged)
        {
            return;
        }

        SlideView slide = _traffic.Slide;
        bool isOnSlide = slide != null && slide.IsNear(from);

        if (isOnSlide)
        {
            _route.Points.Add(slide.FootPoint);
        }

        if (isOnSlide || IsNearHole(from))
        {
            AntTrail trail = _traffic.FindTrail(spot.Loot);
            _traffic.AddAroundHoles(_route.Points, _route.FindEnd(from), trail.Start);
            trail.AddOutbound(_route.Points, _route.FindEnd(from), loot, _lane);
            _traffic.AddAroundHoles(_route.Points, _route.FindEnd(from), loot);
        }

        if (isRightSlot && from.x < loot.x)
        {
            _route.AddFrontDetour(loot, spot.WholeHalfWidth, true);
        }
    }

    // 짐을 문 장물이 이미 없어졌으면 spot은 null이다.
    public void PlanExit(Vector2 from, LootBiteView spot, bool isRightSlot)
    {
        _route.Clear();

        if (_isWinged)
        {
            return;
        }

        if (isRightSlot)
        {
            _route.AddFrontDetour(spot.transform.position, spot.WholeHalfWidth, false);
        }

        AntTrail trail = spot != null ? _traffic.FindTrail(spot.Loot) : _traffic.HoleTrail;
        trail.AddInbound(_route.Points, _route.FindEnd(from), _lane);
        _route.KeepSoFar();
    }

    // 미끄럼틀은 화면이 멀어지는 동안에만 움직이지만, 그때도 위 끝에 닿게 매번 다시 잇는다.
    public void PlanSlide()
    {
        _route.TrimToKept();
        _route.Points.Add(_traffic.Slide.FootPoint);
        _route.Points.Add(_traffic.Slide.DeckPoint);
    }

    // 모일 자리는 계속 바뀌므로 장물을 돌아 큰 길로 오는 데까지만 남기고 매번 다시 잇는다.
    public void PlanQueue(Vector2 from, HoleView hole, int queueIndex)
    {
        _route.TrimToKept();

        if (_isWinged)
        {
            _route.Points.Add(hole.FindQueuePoint(queueIndex));
            return;
        }

        Vector2 goal = hole.FindQueuePoint(queueIndex);
        _traffic.AddAroundHoles(_route.Points, _route.FindEnd(from), goal);
        _route.Points.Add(goal);
    }

    private bool IsNearHole(Vector2 point)
    {
        return _traffic.FirstHole.IsNear(point)
            || (_traffic.SecondHole != null && _traffic.SecondHole.IsNear(point));
    }
}
