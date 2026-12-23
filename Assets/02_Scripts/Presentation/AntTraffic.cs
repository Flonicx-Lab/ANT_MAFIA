using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 개미마다 쓸 구멍과 큰 길, 구멍 앞에 설 차례를 정한다.
public class AntTraffic
{
    private const int OrderPerUnit = 100;
    private const float StartleDistance = 1.2f;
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
    // 설 장물이 없는 개미에게 이번 프레임에 구멍마다 나눠 준 자리 수다
    private int _firstIdleCount;
    private int _secondIdleCount;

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

        return (ant.IsAttached && ant.Spot.IsInSky) || ant.IsCarriedAloft || IsOnBridge(foot) || isOverSky;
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

        _holeTrail.Shape(_hole.FindQueuePoint(0), _holeLoots, _ants);

        if (Slide != null)
        {
            _slideTrail.Shape(Slide.FootPoint, _slideLoots, _ants);
        }

        _firstIdleCount = 0;
        _secondIdleCount = 0;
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

    // 기다리는 개미는 짐을 문 무리 바로 뒤에 선다.
    public int TakeIdleIndex(HoleView hole)
    {
        int idleIndex = hole == _hole ? _firstIdleCount++ : _secondIdleCount++;

        return CountLoaded(hole) + hole.QueueShift + idleIndex;
    }

    // 나르는 개미는 줄 끝에 먼저 닿을 순서대로 선다.
    public int FindQueueIndex(HeistAntView view)
    {
        int index = view.Hole.QueueShift;

        foreach (ColonyAnt queued in _game.HoleQueue)
        {
            if (queued == view.Ant)
            {
                return index;
            }

            index += _viewsByAnt[queued].Hole == view.Hole ? 1 : 0;
        }

        bool isListedBefore = true;

        foreach (HeistAntView other in _ants)
        {
            isListedBefore &= other != view;

            if (other == view || other.Hole != view.Hole || !IsWalkingToHole(other.Ant))
            {
                continue;
            }

            double gap = other.Ant.RemainingSeconds - view.Ant.RemainingSeconds;
            index += gap < 0d || (gap == 0d && isListedBefore) ? 1 : 0;
        }

        return index;
    }

    private static bool IsWalkingToHole(ColonyAnt ant) => ant.State == AntState.Carrying && !ant.IsBoundForSlide;

    private int CountLoaded(HoleView hole)
    {
        int count = 0;

        foreach (HeistAntView view in _ants)
        {
            bool isLoaded = view.Ant.State == AntState.Queuing || IsWalkingToHole(view.Ant);
            count += isLoaded && view.Hole == hole ? 1 : 0;
        }

        return count;
    }
}
