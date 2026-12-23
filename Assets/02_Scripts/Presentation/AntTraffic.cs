using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 개미마다 쓸 구멍과 큰 길, 구멍 앞에 설 차례를 정한다.
public class AntTraffic
{
    private const int OrderPerUnit = 100;
    private const float StartleDistance = 1.2f;
    private const float InnerPlaceWeight = 1.5f; // 1이면 줄 끝이 아무리 멀어도 한 갈래로만 선다
    private const float PushingPenalty = 100f; // 다른 갈래가 하나라도 비었으면 그리로 간다
    private const int NoFile = -1;
    private const int HeadFile = -2; // 갈래를 떠나 놓는 자리로 가고 있다
    private const int FlyingOrderBoost = 1500; // 걷는 개미와 장물보다 앞에 그린다

    private readonly HeistGame _game;
    private readonly HoleView _hole;
    private readonly MapGoodsView _goods;
    private readonly HelperCrew _helpers;
    private readonly AntTrail _holeTrail = new();
    private readonly AntTrail _slideTrail = new();
    private readonly List<LootBiteView> _holeLoots = new();
    private readonly List<LootBiteView> _slideLoots = new();
    private readonly List<HeistAntView> _ants = new();
    private readonly Dictionary<ColonyAnt, HeistAntView> _viewsByAnt = new();
    private readonly List<HeistAntView> _turns = new();
    private readonly Dictionary<HeistAntView, int> _filesByAnt = new(); // 구멍 앞에서 선 갈래다
    // 줄 끝보다 구멍에 가까운 곳에서 짐을 문 개미가 줄이 당겨 올 때까지 비켜서 기다리는 자리다
    private readonly Dictionary<HeistAntView, Vector2> _asidesByAnt = new();

    public IReadOnlyList<HeistAntView> Ants => _ants;
    public HoleView FirstHole => _hole;

    // 사지 않았으면 null이다.
    public HoleView SecondHole => _goods.SecondHole;
    public SlideView Slide => _goods.Slide;

    // 달을 열기 전에는 null이다.
    public MoonBridgeView Bridge { get; private set; }
    public AntTrail HoleTrail => _holeTrail;
    public AntTrail SlideTrail => _slideTrail;

    public AntTraffic(HeistGame game, HoleView hole, MapGoodsView goods, HelperCrew helpers)
    {
        _game = game;
        _hole = hole;
        _goods = goods;
        _helpers = helpers;
    }

    public void Add(HeistAntView ant)
    {
        _ants.Add(ant);
        _viewsByAnt.Add(ant.Ant, ant);
    }

    public bool HasView(ColonyAnt ant) => _viewsByAnt.ContainsKey(ant);

    // 엔진에서 빠진 개미 하나를 떼어 돌려준다. 없으면 null이다. 새 개미를 모두 더한 뒤에 불러야 마릿수로 가릴 수 있다.
    public HeistAntView TakeLost()
    {
        if (_ants.Count <= _game.Ants.Count)
        {
            return null;
        }

        HeistAntView lost = _ants.Find(view => !_game.Ants.Contains(view.Ant));
        _ants.Remove(lost);
        _viewsByAnt.Remove(lost.Ant);
        _filesByAnt.Remove(lost);
        _asidesByAnt.Remove(lost);

        return lost;
    }

    public HeistAntView FindView(ColonyAnt ant) => _viewsByAnt[ant];

    public void OpenBridge(MoonBridgeView bridge) => Bridge = bridge;

    public bool IsOnBridge(Vector2 point) => Bridge != null && Bridge.Curve.IsOn(point);

    // 발밑에 땅이 없다. 나는 개미는 언덕 밑동의 오른쪽 위가 하늘이다.
    public bool IsAloft(HeistAntView ant)
    {
        Vector2 foot = ant.Foot;
        bool isOverSky = ant.IsFlying && Bridge != null
            && foot.x > Bridge.Curve.Foot.x && foot.y > Bridge.Curve.Foot.y;

        return (ant.IsAttached && ant.Spot.IsInSky) || IsOnBridge(foot) || isOverSky;
    }

    // 다리를 걷는 동안에만 몸이 다리를 따라 기운다. 한 번에 maxDegrees까지만 돌린 자세를 돌려준다.
    public Quaternion FindTilt(HeistAntView ant, float maxDegrees)
    {
        bool isTilted = !ant.IsFlying && IsOnBridge(ant.Foot) && !Bridge.Curve.IsPastTop(ant.Foot);
        float degrees = isTilted ? Bridge.Curve.FindDegrees(Bridge.Curve.FindDistance(ant.Foot)) : 0f;

        return Quaternion.RotateTowards(ant.transform.rotation, Quaternion.Euler(0f, 0f, degrees), maxDegrees);
    }

    // 장물에 붙은 개미는 그 장물에 맞춘다. 하늘에서는 날개개미도 달 앞으로 올리지 않는다.
    public int FindOrder(HeistAntView ant, int slot)
    {
        if (ant.IsAttached)
        {
            return ant.Spot.SortingOrder + ant.Spot.FindSlotOrder(slot);
        }

        return FindWalkingOrder(ant) + (ant.IsFlying && !IsAloft(ant) ? FlyingOrderBoost : 0);
    }

    // 걷는 개미는 발 높이 순서로 그린다.
    private int FindWalkingOrder(HeistAntView ant)
    {
        Vector2 foot = ant.transform.position;

        if (Slide != null && ant.Ant.IsBoundForSlide && !ant.IsFlying && Slide.IsNear(foot))
        {
            return Slide.AntSortingOrder;
        }

        return -Mathf.RoundToInt(foot.y * OrderPerUnit);
    }

    // 장물과 개미가 바뀐 만큼 큰 길을 다시 잡는다. 미끄럼틀을 쓰는 장물의 길은 미끄럼틀에서 시작한다.
    public void Shape(IReadOnlyList<LootBiteView> loots)
    {
        _holeLoots.Clear();
        _slideLoots.Clear();

        foreach (LootBiteView loot in loots)
        {
            (_game.IsSlideLoot(loot.Loot) ? _slideLoots : _holeLoots).Add(loot);
        }

        _holeTrail.Shape(_hole.HeadPoint, _holeLoots, _ants);

        if (Slide != null)
        {
            _slideTrail.Shape(Slide.FootPoint, _slideLoots, _ants);
        }

        SortTurns();
    }

    // 곁에 떨어진 것에 가까운 개미만 움찔한다.
    public void Startle(Vector2 point)
    {
        foreach (HeistAntView ant in _ants)
        {
            if (!ant.IsFlying && Vector2.Distance(ant.Foot, point) < StartleDistance)
            {
                ant.Startle();
            }
        }
    }

    public AntTrail FindTrail(Loot loot) => _game.IsSlideLoot(loot) ? _slideTrail : _holeTrail;

    public void Separate(float deltaSeconds) => _holeTrail.Separate(_ants, deltaSeconds);

    // 지나는 길에 있는 구멍을 모두 돌아간다.
    public void AddAroundHoles(List<Vector2> path, Vector2 from, Vector2 goal)
    {
        _hole.AddAround(path, from, goal);

        if (SecondHole != null)
        {
            SecondHole.AddAround(path, path.Count > 0 ? path[^1] : from, goal);
        }
    }

    // 짐을 문 개미가 적게 향하는 구멍이다. 한 번 정하면 놓을 때까지 바꾸지 않는다.
    public HoleView PickHole()
    {
        return SecondHole != null && CountLoaded(SecondHole) < CountLoaded(_hole) ? SecondHole : _hole;
    }

    // 첫 구멍이 막힌 동안에는 엔진도 두 번째 구멍으로 받는다.
    public HoleView FindOpenHole(HoleView hole) => _game.IsHoleBlocked && SecondHole != null ? SecondHole : hole;

    // 꿀단지개미는 첫 구멍 둘레에만 선다.
    public HoneyPotAntView FindReceiver(HoleView hole) => hole == _hole ? _helpers.FindReceiver() : null;

    // 기다리는 개미도 두 구멍에 반씩 나눈다. 개미마다 늘 같은 구멍이라 오락가락하지 않는다.
    public HoleView PickIdleHole(int lane) => SecondHole != null && lane % 2 == 1 ? SecondHole : _hole;

    // 갈래를 한 번 정하면 놓을 때까지 바꾸지 않아, 앞이 빠질 때마다 구멍 쪽으로만 당겨진다.
    // 짐을 문 첫 개미는 갈래를 떠나 놓는 자리로 간다.
    public Vector2 FindQueuePoint(HeistAntView view)
    {
        HolePlaces places = view.Hole.Places;
        int file = _filesByAnt.GetValueOrDefault(view, NoFile);

        if (file == HeadFile || (view.Hole.IsHeadFree && IsNext(view)))
        {
            _filesByAnt[view] = HeadFile;
            _asidesByAnt.Remove(view);
            return view.Hole.HeadPoint;
        }

        // 땅이나 장물이 바뀌어 갈래가 짧아졌으면 다시 고른다.
        bool isJoining = file == NoFile;

        if (isJoining || file >= places.FileCount || CountAhead(view, file) >= places.CountIn(file))
        {
            file = PickFile(view);
            _filesByAnt[view] = file;
        }

        Vector2 place = places.Find(file, CountAhead(view, file));

        if (isJoining && IsLoaded(view.Ant) && IsFartherOut(view.Hole, place, view.Foot))
        {
            _asidesByAnt[view] = places.FindAside(view.Foot, _asidesByAnt.Values);
        }

        if (_asidesByAnt.TryGetValue(view, out Vector2 aside) && IsFartherOut(view.Hole, place, aside))
        {
            return aside;
        }

        _asidesByAnt.Remove(view);

        return place;
    }

    private static bool IsFartherOut(HoleView hole, Vector2 point, Vector2 other)
    {
        return Vector2.Distance(point, hole.Center) > Vector2.Distance(other, hole.Center);
    }

    // 이번 프레임에 구멍에 놓을 차례대로 세운다. 같으면 먼저 온 개미가 앞이고, 짐이 없는 개미는 맨 뒤다.
    private void SortTurns()
    {
        _turns.Clear();

        foreach (ColonyAnt queued in _game.HoleQueue)
        {
            _turns.Add(_viewsByAnt[queued]);
        }

        int queuedCount = _turns.Count;

        foreach (HeistAntView view in _ants)
        {
            if (!IsWalkingToHole(view.Ant))
            {
                continue;
            }

            int index = _turns.Count;

            while (index > queuedCount && _turns[index - 1].Ant.RemainingSeconds > view.Ant.RemainingSeconds)
            {
                index--;
            }

            _turns.Insert(index, view);
        }

        foreach (HeistAntView view in _ants)
        {
            if (IsLoaded(view.Ant))
            {
                continue;
            }

            _turns.Add(view);
            LeaveFile(view);
        }
    }

    // 짐을 놓았거나 갈 장물이 생긴 개미는 줄에서 빠진다. 기다리는 개미는 선 자리를 지킨다.
    private void LeaveFile(HeistAntView view)
    {
        bool isIdle = view.Ant.State is AntState.Returning or AntState.Waiting && view.Spot == null && !view.IsDropping;

        _asidesByAnt.Remove(view);

        if (!isIdle || _filesByAnt.GetValueOrDefault(view, NoFile) == HeadFile)
        {
            _filesByAnt.Remove(view);
        }
    }

    // 들러 가도 가장 덜 돌아가는 갈래다. 놓는 자리를 지나쳤다 되돌아오는 구멍 반대편은 앞쪽이 길어진 뒤에만 쓴다.
    private int PickFile(HeistAntView view)
    {
        HolePlaces places = view.Hole.Places;
        int nearest = 0;
        float nearestDistance = float.MaxValue;

        for (int file = 0; file < places.FileCount; file++)
        {
            int row = CountOthers(view, file);

            if (row >= places.CountIn(file))
            {
                continue;
            }

            Vector2 place = places.Find(file, row);
            float distance = Vector2.Distance(view.Foot, place)
                + (Vector2.Distance(place, view.Hole.HeadPoint) * InnerPlaceWeight);
            // 먼저 놓을 개미가 끼어들면 서 있던 개미가 뒤로 물러서야 한다.
            distance += CountAhead(view, file) < row ? PushingPenalty : 0f;

            if (distance < nearestDistance)
            {
                nearest = file;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private int CountOthers(HeistAntView view, int file)
    {
        int count = 0;

        foreach (HeistAntView other in _turns)
        {
            count += other != view && IsInFile(other, view.Hole, file) ? 1 : 0;
        }

        return count;
    }

    private int CountAhead(HeistAntView view, int file)
    {
        int count = 0;

        foreach (HeistAntView other in _turns)
        {
            if (other == view)
            {
                break;
            }

            count += IsInFile(other, view.Hole, file) ? 1 : 0;
        }

        return count;
    }

    private bool IsInFile(HeistAntView view, HoleView hole, int file)
    {
        return view.Hole == hole && _filesByAnt.GetValueOrDefault(view, NoFile) == file;
    }

    // 짐을 문 개미 가운데 맨 앞이고, 놓는 자리로 이미 가는 개미도 없다.
    private bool IsNext(HeistAntView view)
    {
        if (!IsLoaded(view.Ant) || CountOthers(view, HeadFile) > 0)
        {
            return false;
        }

        foreach (HeistAntView other in _turns)
        {
            if (other.Hole == view.Hole)
            {
                return other == view;
            }
        }

        return false;
    }

    private static bool IsLoaded(ColonyAnt ant) => ant.State == AntState.Queuing || IsWalkingToHole(ant);

    private static bool IsWalkingToHole(ColonyAnt ant) => ant.State == AntState.Carrying && !ant.IsBoundForSlide;

    private int CountLoaded(HoleView hole)
    {
        int count = 0;

        foreach (HeistAntView view in _ants)
        {
            count += IsLoaded(view.Ant) && view.Hole == hole ? 1 : 0;
        }

        return count;
    }
}
