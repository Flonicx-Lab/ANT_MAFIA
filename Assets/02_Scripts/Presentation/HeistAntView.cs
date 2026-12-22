using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 새 엔진의 개미 한 마리를 상태에 맞는 자리로 걷게 하고 깨물고 놓는 때를 몸에 전한다.
public class HeistAntView : MonoBehaviour
{
    private const float DashSpeed = 8f;
    private const float BiteDepth = 0.04f;
    private const float FrontDetourY = -0.25f;
    private const float QueueSpeed = 2.2f;
    private const float QueueCatchUpRate = 3f;
    private const float DropSeconds = 0.2f;
    private const float DropTimeRatio = 0.35f;
    private const float EmergeSeconds = 0.3f;
    private const float EmergeSize = 0.25f;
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
    private HoleView _hole;
    private int _detourCount;
    private float _emergeRatio;
    private float _dropRatio;
    private float _dropDuration;
    private bool _isHolding;
    private decimal _cargoAmount;
    private int _slot;
    private AntState _shownState;
    private double _biteSeconds;
    private int _pullTurns;
    private LootLiftView _lift;

    public ColonyAnt Ant { get; private set; }
    public LootBiteView Spot { get; private set; }
    public bool IsBiting => Ant.State == AntState.Biting;
    public bool IsDropping { get; private set; }

    // 엔진은 이미 받았지만 화면에서는 아직 입에 문 돈이다.
    public decimal ArrivingAmount => IsDropping && _isHolding ? _cargoAmount : 0m;

    private Vector2 Position
    {
        get => transform.position;
        set => transform.position = value;
    }

    private Vector2 MouthPosition => transform.TransformPoint(s_mouthOffset);

    private float Facing => _slot == RightSlot ? -1f : 1f;

    // 새 개미는 구멍 속에서 작게 시작해 걸어 나온다.
    public void Begin(ColonyAnt ant, CrumbView crumbs, HoleView hole)
    {
        Ant = ant;
        _crumbs = crumbs;
        _hole = hole;
        _shownState = ant.State;
        Position = hole.PickEmergePoint();
        _body.SetPieceShown(false);
        Face(1f);
    }

    // 이어 연 판에서만 부른다. 잡아 둔 길의 그만큼을 이미 걸은 것으로 옮긴다.
    public void SkipAhead(float pathRatio)
    {
        _emergeRatio = 1f;
        WalkPath(CalculatePathLength() * pathRatio);
        Face(transform.localScale.x);
        ApplyOrder();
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

    public void JoinLift(LootLiftView lift)
    {
        _lift = lift;
        lift.Join(this);
    }

    public void LeaveSpot()
    {
        ReleaseSpot();
        ClearPath();
    }

    // 설 장물이 없을 때 기다릴 곳으로 간다.
    public void HeadTo(Vector2 point)
    {
        ClearPath();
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

    // 줄의 차례는 짐을 문 개미만 쓴다.
    public void Follow(float deltaSeconds, int queueIndex)
    {
        Vector2 previous = Position;
        _emergeRatio = Mathf.MoveTowards(_emergeRatio, 1f, deltaSeconds / EmergeSeconds);
        _body.Stand();

        switch (Ant.State)
        {
            case AntState.Returning when IsDropping:
                FollowDrop(deltaSeconds);
                break;
            case AntState.Returning:
                FollowWalk(deltaSeconds);
                break;
            case AntState.Carrying:
                PlanQueue(queueIndex);
                FollowWalk(deltaSeconds);
                break;
            case AntState.Queuing:
                FollowQueue(deltaSeconds, queueIndex);
                break;
            case AntState.Biting:
                FollowBite(deltaSeconds);
                break;
            case AntState.Lifting:
                FollowLift(deltaSeconds);
                break;
        }

        Face(transform.localScale.x);
        _body.Advance(deltaSeconds, transform.InverseTransformVector(Position - previous));
        ApplyOrder();
    }

    private void ApplyStateChange(AntState previous)
    {
        // 놓는 도중에 다음 일이 시작되면 남은 동작만 줄이고 조각은 반드시 구멍에 넣는다.
        if (IsDropping)
        {
            FinishDrop();
        }

        if (previous == AntState.Biting && Ant.State == AntState.Carrying)
        {
            TearOff();
        }

        if (_isHolding && Ant.State is not (AntState.Carrying or AntState.Queuing))
        {
            StartDrop();
        }

        if (Ant.State == AntState.Biting)
        {
            _biteSeconds = 0d;
        }

        // 들기가 끝난 장물은 곧 없어진다.
        _lift = null;

        if (Ant.State == AntState.Lifting)
        {
            _body.SetMouthOpen(false);
            LeaveSpot();
        }
    }

    private void TearOff()
    {
        Vector2 mouth = MouthPosition;
        _body.SetMouthOpen(true);
        _body.SetPieceShown(true);
        _isHolding = true;
        _cargoAmount = Ant.CargoAmount;
        _crumbs.Burst(mouth, Position.y, TearCrumbs);

        if (Spot != null)
        {
            Spot.AddBite(mouth);
        }

        PlanExit();
        ReleaseSpot();
    }

    private void StartDrop()
    {
        IsDropping = true;
        _dropRatio = 0f;
        _dropDuration = Mathf.Max(0.01f, Mathf.Min(DropSeconds, (float)Ant.RemainingSeconds * DropTimeRatio));
        ClearPath();
    }

    private void FinishDrop()
    {
        ReleasePiece();
        _hole.LeaveDropPlace(this);
        IsDropping = false;
    }

    private void ReleasePiece()
    {
        if (!_isHolding)
        {
            return;
        }

        _isHolding = false;
        _body.SetPieceShown(false);
        _body.SetMouthOpen(false);
        _hole.Drop(MouthPosition, _cargoAmount);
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
        ClearPath();
        Vector2 loot = Spot.transform.position;

        if (_hole.IsNear(Position))
        {
            _hole.AddExitPath(_path, loot);
        }

        if (_slot == RightSlot && Position.x < loot.x)
        {
            _path.Add(loot + new Vector2(-1f, FrontDetourY));
            _path.Add(loot + new Vector2(0.7f, FrontDetourY));
        }

        _path.Add(CalculateStandPoint());
    }

    private void PlanExit()
    {
        ClearPath();

        if (Spot != null && _slot == RightSlot)
        {
            Vector2 loot = Spot.transform.position;
            _path.Add(loot + new Vector2(0.7f, FrontDetourY));
            _path.Add(loot + new Vector2(-1f, FrontDetourY));
        }

        _detourCount = _path.Count;
    }

    // 줄 끝은 계속 바뀌므로 장물을 도는 길만 남기고 매번 다시 잇는다.
    private void PlanQueue(int queueIndex)
    {
        _path.RemoveRange(_detourCount, _path.Count - _detourCount);
        Vector2 from = _detourCount > 0 ? _path[^1] : Position;
        _hole.AddQueuePath(_path, from, queueIndex);
    }

    private void ClearPath()
    {
        _path.Clear();
        _detourCount = 0;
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

    private void FollowQueue(float deltaSeconds, int queueIndex)
    {
        PlanQueue(queueIndex);
        float length = CalculatePathLength();
        WalkPath(Mathf.Max(QueueSpeed, length * QueueCatchUpRate) * deltaSeconds);

        if (_path.Count == 0)
        {
            Face(_hole.FindQueueFacing(queueIndex));
        }

        if (length > 0.01f)
        {
            _body.Walk();
        }
    }

    // 앞 절반은 고개를 숙이고, 조각을 놓은 뒤 든다.
    private void FollowDrop(float deltaSeconds)
    {
        if (!_hole.TryTakeDropPlace(this, out Vector2 point))
        {
            return;
        }

        if (Vector2.Distance(Position, point) > 0.02f)
        {
            Position = Vector2.MoveTowards(Position, point, DashSpeed * deltaSeconds);
            Face(point.x - Position.x > 0.01f ? 1f : -1f);
            _body.Walk();
            return;
        }

        Face(_hole.FindQueueFacing(0));
        _dropRatio += deltaSeconds / _dropDuration;

        if (_dropRatio < 0.5f)
        {
            _body.Bow();
            return;
        }

        ReleasePiece();

        if (_dropRatio >= 1f)
        {
            FinishDrop();
        }
    }

    private void FollowLift(float deltaSeconds)
    {
        Vector2 next = _lift.MoveHolder(this, Position, deltaSeconds);
        Face(_lift.HasGathered || next == Position ? -1f : next.x - Position.x);
        _lift.PoseHolder(_body, next != Position);
        Position = next;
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
            _detourCount = Mathf.Max(0, _detourCount - 1);
        }
    }

    private void Face(float direction)
    {
        float side = direction < 0f ? -1f : 1f;

        if (side * transform.localScale.x < 0f)
        {
            _body.Turn();
        }

        float size = Mathf.Lerp(EmergeSize, 1f, _emergeRatio);
        transform.localScale = new Vector3(side * size, size, 1f);
    }

    // 장물에 붙어 있으면 그 장물 앞에, 아니면 발 높이 순서로 그린다.
    private void ApplyOrder()
    {
        if (_lift != null && _lift.HasGathered)
        {
            _sorting.sortingOrder = _lift.FindHolderOrder(this);
            return;
        }

        bool isAttached = Spot != null && _path.Count == 0;
        _sorting.sortingOrder = isAttached
            ? Spot.SortingOrder + s_slotOrders[_slot]
            : -Mathf.RoundToInt(Position.y * OrderPerUnit);
    }
}
