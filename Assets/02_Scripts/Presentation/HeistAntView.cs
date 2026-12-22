using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 새 엔진의 개미 한 마리를 상태에 맞는 자리로 걷게 하고 깨무는 때를 몸에 전한다.
public class HeistAntView : MonoBehaviour
{
    private const float ExitX = -10f;
    private const float DashSpeed = 8f;
    private const float BiteDepth = 0.04f;
    private const float FrontDetourY = -0.45f;
    private const int RightSlot = 1;
    private const int OrderPerUnit = 100;
    private const int RamCrumbs = 3;
    private const int PullCrumbs = 2;
    private const int TearCrumbs = 9;
    // 발 가운데 바닥에서 벌린 턱 사이까지다.
    private static readonly Vector2 s_mouthOffset = new(0.37f, 0.275f);
    private static readonly int[] s_slotOrders = { 2, 2, 3 };

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SortingGroup _sorting;

    private readonly List<Vector2> _path = new();
    private CrumbView _crumbs;
    private int _slot;
    private AntState _shownState;
    private double _biteSeconds;
    private int _pullTurns;

    public ColonyAnt Ant { get; private set; }
    public LootBiteView Spot { get; private set; }
    public bool IsBiting => Ant.State == AntState.Biting;

    private Vector2 Position
    {
        get => transform.position;
        set => transform.position = value;
    }

    private Vector2 MouthPosition => transform.TransformPoint(s_mouthOffset);

    private float Facing => _slot == RightSlot ? -1f : 1f;

    public void Begin(ColonyAnt ant, CrumbView crumbs, float laneY)
    {
        Ant = ant;
        _crumbs = crumbs;
        _shownState = ant.State;
        Position = new Vector2(ExitX, laneY);
        _body.SetPieceShown(false);
    }

    // 그 장물에 설 자리가 있으면 차지하고 그리로 향한다.
    public bool TrySetSpot(LootBiteView loot)
    {
        if (Spot == loot)
        {
            return true;
        }

        LeaveSpot();

        if (!loot.TryClaim(this, IsBiting, out _slot))
        {
            return false;
        }

        Spot = loot;
        _biteSeconds = 0d;
        PlanApproach();

        return true;
    }

    public void LeaveSpot()
    {
        ReleaseSpot();
        _path.Clear();
    }

    // 설 장물이 없을 때 기다릴 곳으로 간다.
    public void HeadTo(Vector2 point)
    {
        _path.Clear();
        _path.Add(point);
    }

    // 자리를 고르기 전에 부른다. 상태가 바뀌며 지우는 경로가 새로 잡은 경로를 덮지 않게 한다.
    public void ObserveState()
    {
        if (_shownState != Ant.State)
        {
            ApplyStateChange(_shownState);
            _shownState = Ant.State;
        }
    }

    public void Follow(float deltaSeconds)
    {
        _body.Stand();

        switch (Ant.State)
        {
            case AntState.Returning:
            case AntState.Carrying:
                FollowWalk(deltaSeconds);
                break;
            case AntState.Queuing:
                Position = new Vector2(ExitX, Position.y);
                break;
            case AntState.Biting:
                FollowBite(deltaSeconds);
                break;
        }

        _body.Advance(deltaSeconds);
        ApplyOrder();
    }

    private void ApplyStateChange(AntState previous)
    {
        if (previous == AntState.Biting && Ant.State == AntState.Carrying)
        {
            TearOff();
        }

        if (Ant.State == AntState.Returning)
        {
            _body.SetPieceShown(false);
            _body.SetMouthOpen(false);

            if (previous is AntState.Carrying or AntState.Queuing)
            {
                Position = new Vector2(ExitX, Position.y);
                _path.Clear();
            }
        }

        if (Ant.State == AntState.Biting)
        {
            _biteSeconds = 0d;
        }
    }

    private void TearOff()
    {
        Vector2 mouth = MouthPosition;
        _body.SetMouthOpen(true);
        _body.SetPieceShown(true);
        _crumbs.Burst(mouth, Position.y, TearCrumbs);

        if (Spot != null)
        {
            Spot.AddBite(mouth);
        }

        PlanExit();
        ReleaseSpot();
    }

    private void ReleaseSpot()
    {
        if (Spot != null)
        {
            Spot.Release(_slot);
        }

        Spot = null;
    }

    // 오른쪽 자리는 장물 앞을 돌아서 드나든다.
    private void PlanApproach()
    {
        _path.Clear();
        Vector2 loot = Spot.transform.position;

        if (_slot == RightSlot && Position.x < loot.x)
        {
            _path.Add(loot + new Vector2(-1f, FrontDetourY));
            _path.Add(loot + new Vector2(0.7f, FrontDetourY));
        }

        _path.Add(CalculateStandPoint());
    }

    private void PlanExit()
    {
        _path.Clear();

        if (Spot != null && _slot == RightSlot)
        {
            Vector2 loot = Spot.transform.position;
            _path.Add(loot + new Vector2(0.7f, FrontDetourY));
            _path.Add(loot + new Vector2(-1f, FrontDetourY));
        }

        _path.Add(new Vector2(ExitX, Position.y));
    }

    private Vector2 CalculateStandPoint()
    {
        return Spot.FindContact(_slot) - new Vector2((s_mouthOffset.x - BiteDepth) * Facing, s_mouthOffset.y);
    }

    // 엔진이 정한 남은 시간에 딱 맞게 도착한다.
    private void FollowWalk(float deltaSeconds)
    {
        if (_path.Count == 0)
        {
            return;
        }

        if (Spot != null)
        {
            _path[^1] = CalculateStandPoint();
        }

        double remaining = System.Math.Max(0d, Ant.RemainingSeconds);
        WalkPath(CalculatePathLength() * (float)(deltaSeconds / (remaining + deltaSeconds)));
        _body.Walk();
    }

    // 자리에 닿고 장물이 땅에 내려앉은 뒤부터 깨문다.
    private void FollowBite(float deltaSeconds)
    {
        if (Spot == null)
        {
            return;
        }

        Vector2 stand = CalculateStandPoint();

        if (_path.Count > 0)
        {
            _path[^1] = stand;
            WalkPath(DashSpeed * deltaSeconds);
            _body.Walk();
            return;
        }

        Position = Vector2.MoveTowards(Position, stand, DashSpeed * deltaSeconds);
        Face(Facing);

        if (Spot.IsLanded)
        {
            Chew();
        }
    }

    private void Chew()
    {
        if (_biteSeconds <= 0d)
        {
            _biteSeconds = System.Math.Max(Ant.RemainingSeconds, 0.01d);
            _pullTurns = 0;
            _crumbs.Burst(MouthPosition, Position.y, RamCrumbs);
        }

        float progress = Mathf.Clamp01(1f - (float)(Ant.RemainingSeconds / _biteSeconds));
        _body.Bite(progress);
        int turns = _body.CountPullTurns(progress);

        if (turns > _pullTurns)
        {
            _pullTurns = turns;
            _crumbs.Burst(MouthPosition, Position.y, PullCrumbs);
        }
    }

    private float CalculatePathLength()
    {
        float length = 0f;
        Vector2 from = Position;

        foreach (Vector2 point in _path)
        {
            length += Vector2.Distance(from, point);
            from = point;
        }

        return length;
    }

    private void WalkPath(float step)
    {
        while (_path.Count > 0)
        {
            Vector2 next = _path[0];
            float distance = Vector2.Distance(Position, next);

            if (Mathf.Abs(next.x - Position.x) > 0.01f)
            {
                Face(next.x - Position.x);
            }

            if (distance > step + 0.001f)
            {
                Position = Vector2.MoveTowards(Position, next, step);
                return;
            }

            Position = next;
            step -= distance;
            _path.RemoveAt(0);
        }
    }

    private void Face(float direction)
    {
        transform.localScale = new Vector3(direction < 0f ? -1f : 1f, 1f, 1f);
    }

    // 장물에 붙어 있으면 그 장물 앞에, 아니면 발 높이 순서로 그린다.
    private void ApplyOrder()
    {
        bool isAttached = Spot != null && _path.Count == 0;
        _sorting.sortingOrder = isAttached
            ? Spot.SortingOrder + s_slotOrders[_slot]
            : -Mathf.RoundToInt(Position.y * OrderPerUnit);
    }
}
