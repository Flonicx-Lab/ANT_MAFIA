using UnityEngine;

// 개미 한 마리가 구멍과 장물 사이를 오갈 길을 고른다. 걷는 개미는 큰 길로 돌아가고 나는 개미는 곧게 간다.
public class AntPathPlanner
{
    private const float ArriveDistance = 0.02f;
    private const float ReturnDistance = 0.3f;

    private readonly AntRoute _route;
    private readonly AntTraffic _traffic;
    private readonly bool _isWinged;
    private readonly int _lane;
    private bool _hasFilledBridge; // 이번에 가는 길에 이미 한 마리를 이어 붙였다

    // lane은 길을 함께 쓰는 개미들 사이에서 몇 번째인지다.
    public AntPathPlanner(AntRoute route, AntTraffic traffic, int lane, bool isWinged)
    {
        _route = route;
        _traffic = traffic;
        _lane = lane;
        _isWinged = isWinged;
    }

    // 걷는 개미는 하늘의 장물에 다리로만 간다.
    public bool IsClimbing(LootBiteView spot) => !_isWinged && spot != null && spot.IsInSky;

    // 다리가 아직 달에 닿지 않아 끝에서 기다려야 한다.
    public bool IsCutOff(LootBiteView spot) => IsClimbing(spot) && !_traffic.Bridge.IsComplete;

    // 붙어 설 자리까지의 마지막 한 점은 부르는 쪽이 더한다.
    public void PlanApproach(Vector2 from, LootBiteView spot, bool isRightSlot)
    {
        _route.Clear();
        _hasFilledBridge = false;
        Vector2 loot = spot.GroundPoint;

        if (_isWinged)
        {
            return;
        }

        LeaveBridge(from, spot);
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

        if (spot.IsInSky)
        {
            _route.KeepSoFar();
            return;
        }

        if (isRightSlot && from.x < loot.x)
        {
            _route.AddFrontDetour(loot, spot.WholeHalfWidth, true);
        }
    }

    // 붙어 설 자리가 옮겨 가면 길의 끝도 따라간다.
    public void RefreshApproach(HeistAntView ant, Vector2 stand)
    {
        if (IsClimbing(ant.Spot))
        {
            PlanClimb(ant.Foot, stand, ant.Ant.Evolution);
        }
        else if (_route.Points.Count > 0)
        {
            _route.Points[^1] = stand;
        }
    }

    // 모여드는 동안 달이 움직일 수 있어 매번 처음부터 다시 잇는다.
    public void PlanLift(Vector2 from, Vector2 hold)
    {
        _route.Clear();
        AddOverBridge(from, hold);
    }

    // 한 마리를 이어 붙인 개미는 밑동까지 내려왔다가 다시 오른다. 오는 개미가 적어도 다리가 끝까지 이어진다.
    public Vector2 FindWaitPoint(Vector2 from)
    {
        MoonBridgeView bridge = _traffic.Bridge;
        Vector2 back = bridge.FindReturnPoint(_lane);
        _hasFilledBridge &= Vector2.Distance(from, back) > ReturnDistance;

        return _hasFilledBridge ? back : bridge.FindQueuePoint(this, from);
    }

    // goal은 이 개미가 설 자리다. 짐을 문 장물이 이미 없어졌으면 spot은 null이다.
    public void PlanExit(HeistAntView ant, LootBiteView spot, bool isRightSlot, Vector2 goal)
    {
        Vector2 from = ant.Foot;
        _route.Clear();

        if (_isWinged)
        {
            return;
        }

        LeaveBridge(from, null);

        // 갈 곳도 장물 오른쪽이면 왼쪽으로 돌아 나올 까닭이 없다.
        if (isRightSlot && !spot.IsInSky && (ant.Ant.IsBoundForSlide || goal.x < spot.transform.position.x))
        {
            _route.AddFrontDetour(spot.transform.position, spot.WholeHalfWidth, false);
        }

        AntTrail trail = spot != null ? _traffic.FindTrail(spot.Loot) : _traffic.HoleTrail;
        bool isFromBridge = _route.Points.Count > 0 && _traffic.IsOnBridge(from);
        goal = ant.Ant.IsBoundForSlide ? trail.Start : goal;
        trail.AddInbound(_route.Points, _route.FindEnd(from), goal, _lane);

        // 다리 위의 길은 다리 모양 그대로여야 한다.
        if (!isFromBridge)
        {
            // 갈림목에서도 둥글게 꺾이게 갈 곳까지 이어 다듬고, 갈 곳은 매번 다시 잇는다.
            _route.Points.Add(goal);
            _route.RoundCorners(from);
            _route.Points.RemoveAt(_route.Points.Count - 1);
        }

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
    public void PlanQueue(Vector2 from, Vector2 goal)
    {
        _route.TrimToKept();

        if (_isWinged)
        {
            _route.Points.Add(goal);
            return;
        }

        if (_route.Points.Count == 0)
        {
            LeaveBridge(from, null);
        }

        _traffic.AddAroundHoles(_route.Points, _route.FindEnd(from), goal);
        _route.Points.Add(goal);
    }

    // 다리가 자라는 동안 갈 수 있는 끝이 바뀌므로 다리부터는 매번 다시 잇는다.
    private void PlanClimb(Vector2 from, Vector2 stand, AntEvolution evolution)
    {
        _hasFilledBridge |= !_hasFilledBridge && _traffic.Bridge.TryFill(from, evolution);
        _route.TrimToKept();

        if (_route.Points.Count == 0 && Vector2.Distance(from, stand) < ArriveDistance)
        {
            return;
        }

        AddOverBridge(from, stand);
    }

    private void AddOverBridge(Vector2 from, Vector2 goal)
    {
        _traffic.Bridge.Curve.AddRoute(_route.Points, _route.FindEnd(from), goal);
        _route.Points.Add(goal);
    }

    // 다리나 달에 있던 개미가 땅으로 갈 때는 밑동까지 내려온 뒤 간다.
    private void LeaveBridge(Vector2 from, LootBiteView next)
    {
        if (_traffic.IsOnBridge(from) && (next == null || !next.IsInSky))
        {
            _traffic.Bridge.Curve.AddRoute(_route.Points, from, _traffic.Bridge.Curve.Foot);
        }
    }

    private bool IsNearHole(Vector2 point)
    {
        return _traffic.FirstHole.IsNear(point)
            || (_traffic.SecondHole != null && _traffic.SecondHole.IsNear(point));
    }
}
