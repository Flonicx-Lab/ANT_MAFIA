using UnityEngine;
using UnityEngine.Rendering;

// 새 엔진의 개미 한 마리를 상태에 맞는 자리로 걷게 하고 깨물고 놓는 때를 몸에 전한다.
public class HeistAntView : MonoBehaviour
{
    private const float DashSpeed = 8f;
    private const float BiteDepth = 0.04f;
    private const float QueueSpeed = 2.2f;
    private const float QueueCatchUpRate = 3f;
    private const float DropSeconds = 0.2f;
    private const float DropTimeRatio = 0.35f;
    private const float EmergeSeconds = 0.3f;
    private const float EmergeSize = 0.25f;
    private const float TiltSpeed = 540f;
    private const int TearCrumbs = 9;
    private const float NextBiteGap = 0.42f; // 강철 이빨이 함께 뜯는 옆자리까지다
    private const int FlyingOrderBoost = 1500; // 걷는 개미와 장물보다 앞에 그린다

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SortingGroup _sorting;
    [SerializeField] private AntWings _wings; // 날개개미만 있다
    [SerializeField] private AntEvolutionView _evolution;
    [SerializeField] private AntGearView _gear;
    [SerializeField] private float _size = 1f; // 일개미가 1이다
    [SerializeField] private Vector2 _mouthOffset = new(0.37f, 0.275f); // 발 가운데 바닥에서 벌린 턱 사이까지다

    private readonly AntRoute _route = new();
    private CrumbView _crumbs;
    private AntTraffic _traffic;
    private AntPathPlanner _planner;
    private HoneyPotAntView _receiver; // 조각을 구멍 대신 받아 줄 꿀단지개미다
    private int _lane;
    private float _emergeRatio;
    private float _dropRatio;
    private float _dropDuration;
    private AntCargo _cargo;
    private int _slot;
    private AntState _shownState;
    private AntChew _chew;
    private LootLiftView _lift;

    public ColonyAnt Ant { get; private set; }
    public LootBiteView Spot { get; private set; }
    public AntGearView Gear => _gear;

    // 짐을 놓거나 곁에서 기다릴 구멍이다.
    public HoleView Hole { get; private set; }
    public bool IsBiting => Ant.State == AntState.Biting;
    public bool IsDropping { get; private set; }
    public bool IsFlying => _wings != null && _wings.IsFlying;

    public AntEvolution ShownEvolution => _evolution.Shown;
    public float BodyLift => _wings != null ? _wings.Height * transform.localScale.y : 0f;

    public HeistPurchase Type => Ant.Kind switch
    {
        ColonyAntKind.Soldier => HeistPurchase.Soldier,
        ColonyAntKind.Winged => HeistPurchase.Winged,
        _ => HeistPurchase.Worker
    };

    // 비켜서기 전, 걷는 길 위의 발 자리다.
    public Vector2 Foot => Position;

    // 비켜선 만큼이다. 걷는 길과 도착 시각에는 들어가지 않는다.
    public Vector2 Dodge { get; set; }
    public bool IsOnBridge { get; private set; }
    public bool IsWalking => Ant.State is AntState.Returning or AntState.Carrying && _route.Points.Count > 0;
    public float RemainingLength => _route.CalculateLength(Position);

    // 엔진은 이미 받았지만 화면에서는 아직 입에 문 돈이다.
    public decimal ArrivingAmount => IsDropping && _cargo.IsHeld ? _cargo.Amount : 0m;

    private Vector2 Position { get; set; }

    private Vector2 MouthPosition => transform.TransformPoint(_mouthOffset);

    private float Facing => Spot != null && Spot.IsRightSide(_slot) ? -1f : 1f;

    // 새 개미는 구멍 속에서 작게 시작해 걸어 나온다.
    public void Begin(ColonyAnt ant, CrumbView crumbs, AntTraffic traffic)
    {
        Ant = ant;
        _crumbs = crumbs;
        _chew = new AntChew(_body, crumbs);
        _traffic = traffic;
        Hole = traffic.FirstHole;
        _lane = traffic.Ants.Count;
        _planner = new AntPathPlanner(_route, traffic, _lane, _wings != null);
        _shownState = ant.State;
        _evolution.Restore(ant.Evolution);
        Position = Hole.PickEmergePoint();
        transform.position = Position;
        _cargo = new AntCargo(_body, _gear);
        Face(1f);
    }

    // 이어 연 판에서만 부른다. 잡아 둔 길의 그만큼을 이미 걸은 것으로 옮긴다.
    public void SkipAhead(float pathRatio)
    {
        _emergeRatio = 1f;
        WalkPath(RemainingLength * pathRatio);
        transform.position = Position;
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
        _chew.Reset();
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
        _route.Clear();
    }

    // 설 장물이 없을 때 기다릴 곳으로 간다.
    public void WaitByHole()
    {
        _route.Clear();
        // 놓는 도중에 구멍을 바꾸면 맡아 둔 자리가 풀리지 않는다.
        Hole = IsDropping ? Hole : _traffic.PickIdleHole(_lane);
        _planner.PlanQueue(Position, Hole, _traffic.TakeIdleIndex(Hole));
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
        IsOnBridge = _traffic.IsOnBridge(Position);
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
            case AntState.Carrying when Ant.IsBoundForSlide:
                _planner.PlanSlide();
                FollowWalk(deltaSeconds);
                break;
            case AntState.Carrying:
                _planner.PlanQueue(Position, Hole, _traffic.FindQueueIndex(this));
                FollowWalk(deltaSeconds);
                break;
            case AntState.Queuing:
                int queueIndex = _traffic.FindQueueIndex(this);
                _planner.PlanQueue(Position, Hole, queueIndex);
                FollowSlot(deltaSeconds, Hole.FindQueueFacing(queueIndex));
                break;
            case AntState.Biting:
                FollowBite(deltaSeconds);
                break;
            case AntState.Lifting:
                FollowLift(deltaSeconds);
                break;
            case AntState.Waiting:
                FollowSlot(deltaSeconds, transform.localScale.x);
                break;
        }
    }

    // 모두의 비켜설 자리가 정해진 뒤에 몸을 옮긴다. 다리는 실제로 나아간 만큼 움직인다.
    public void Present(float deltaSeconds)
    {
        Vector2 previous = transform.position;
        transform.position = Position + Dodge;
        var tilt = Quaternion.Euler(0f, 0f, IsFlying ? 0f : _traffic.FindTilt(Position));
        transform.rotation = Quaternion.RotateTowards(transform.rotation, tilt, TiltSpeed * deltaSeconds);
        Face(transform.localScale.x);
        Vector2 movement = transform.InverseTransformVector((Vector2)transform.position - previous);

        if (_wings != null)
        {
            // 함께 들 때는 남은 길이 있어도 내려앉아 걷는다.
            _wings.Follow(deltaSeconds, Ant.State == AntState.Lifting ? 0f : RemainingLength);
        }

        // 바퀴 신발을 차면 빈 입으로 돌아갈 때 다리를 멈추고 미끄러진다.
        bool isGliding = _gear.HasShoes && Ant.State == AntState.Returning && !IsDropping;
        _body.Advance(deltaSeconds, IsFlying || isGliding ? Vector2.zero : movement);
        FollowEvolution(deltaSeconds, movement);
        ApplyOrder();
    }

    // 엔진은 짐이 구멍에 들어갈 때 진화시키지만, 색은 조각이 입을 떠난 뒤에 바꾼다.
    private void FollowEvolution(float deltaSeconds, Vector2 movement)
    {
        if (!_cargo.IsHeld)
        {
            _evolution.Apply(Ant.Evolution);
        }

        _evolution.Follow(deltaSeconds, Ant.State, movement.sqrMagnitude > 0.000001f);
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

        if (_cargo.IsHeld && Ant.State is not (AntState.Carrying or AntState.Queuing))
        {
            StartDrop();
        }

        if (Ant.State == AntState.Biting)
        {
            _chew.Reset();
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
        Vector2 mouth = _planner.IsCutOff(Spot) ? Spot.FindContact(_slot) : MouthPosition;
        _cargo.Take(Ant, Spot != null ? Spot.CargoArt : null);
        bool isRightSlot = Spot != null && Spot.IsRightSide(_slot);

        if (Spot != null)
        {
            _crumbs.Burst(mouth, Position.y, TearCrumbs, Spot.CrumbColor);
            Spot.AddBite(mouth);

            if (_gear.HasTeeth)
            {
                Spot.AddBite(mouth + (Vector2.right * (NextBiteGap * Facing)));
            }
        }

        _planner.PlanExit(Position, Spot, isRightSlot);
        ReleaseSpot();
        Hole = _traffic.PickHole();
    }

    private void StartDrop()
    {
        if (Ant.IsBoundForSlide)
        {
            _cargo.PutOn(_traffic.Slide, MouthPosition);
            _route.Clear();
            return;
        }

        IsDropping = true;
        _receiver = _traffic.FindReceiver(Hole);

        if (_receiver == null)
        {
            Hole = _traffic.FindOpenHole(Hole);
        }

        _dropRatio = 0f;
        _dropDuration = Mathf.Max(0.01f, Mathf.Min(DropSeconds, (float)Ant.RemainingSeconds * DropTimeRatio));
        _route.Clear();
    }

    private void FinishDrop()
    {
        ReleasePiece();
        Hole.LeaveDropPlace(this);
        IsDropping = false;
        _receiver = null;
    }

    private void ReleasePiece() => _cargo.Drop(MouthPosition, Hole, _receiver);

    private void ReleaseSpot()
    {
        if (Spot != null)
        {
            Spot.Release(_slot);
        }

        Spot = null;
    }

    private void PlanApproach()
    {
        _planner.PlanApproach(Position, Spot, Spot.IsRightSide(_slot));
        _route.Points.Add(CalculateStandPoint());
    }

    private Vector2 CalculateStandPoint()
    {
        float reach = (_mouthOffset.x * _size) - BiteDepth;
        Vector2 stand = Spot.FindContact(_slot) - new Vector2(reach * Facing, _mouthOffset.y * _size);

        return _planner.IsCutOff(Spot) ? _planner.FindWaitPoint() : stand;
    }

    // 엔진이 정한 남은 시간에 딱 맞게 도착한다.
    private void FollowWalk(float deltaSeconds)
    {
        if (_route.Points.Count == 0)
        {
            return;
        }

        if (Spot != null)
        {
            _planner.RefreshApproach(this, CalculateStandPoint());
        }

        double remaining = System.Math.Max(0d, Ant.RemainingSeconds);
        WalkPath(RemainingLength * (float)(deltaSeconds / (remaining + deltaSeconds)));
        _body.Walk();
    }

    // 멀리 있을수록 빨리 걸어 무리를 따라잡고, 닿으면 그쪽을 보며 몸을 조금씩 움직인다.
    private void FollowSlot(float deltaSeconds, float facing)
    {
        float length = RemainingLength;
        WalkPath(Mathf.Max(QueueSpeed, length * QueueCatchUpRate) * deltaSeconds);

        if (length > 0.01f)
        {
            _body.Walk();
        }

        if (_route.Points.Count == 0)
        {
            Face(facing);
            _body.Idle(Time.time + _lane);
        }
    }

    // 앞 절반은 고개를 숙이고, 조각을 놓은 뒤 든다.
    private void FollowDrop(float deltaSeconds)
    {
        // 꿀단지개미에게는 선 자리에서 던져 준다.
        Vector2 point = Position;

        if (_receiver == null && !Hole.TryTakeDropPlace(this, out point))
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

        Face(_receiver == null ? Hole.FindQueueFacing(0) : _receiver.Position.x - Position.x);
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
        Vector2 previous = Position;

        if (_lift.IsGatheringOnBridge)
        {
            _planner.PlanLift(Position, _lift.FindHold(this));
            WalkPath(_lift.CalculateGatherStep(RemainingLength, deltaSeconds));
        }
        else
        {
            _route.Clear();
            Position = _lift.MoveHolder(this, Position, deltaSeconds);
        }

        Face(_lift.HasGathered || Position == previous ? -1f : Position.x - previous.x);
        _lift.PoseHolder(_body, Position != previous);
    }

    // 자리에 닿고 장물이 땅에 내려앉은 뒤부터 깨문다.
    private void FollowBite(float deltaSeconds)
    {
        if (Spot == null)
        {
            return;
        }

        _planner.RefreshApproach(this, CalculateStandPoint());

        if (_route.Points.Count > 0)
        {
            WalkPath(DashSpeed * deltaSeconds);
            _body.Walk();
            return;
        }

        Position = Vector2.MoveTowards(Position, CalculateStandPoint(), DashSpeed * deltaSeconds);
        Face(_planner.IsCutOff(Spot) ? 1f : Facing);

        if (Spot.IsLanded && !_planner.IsCutOff(Spot))
        {
            _chew.Advance(Ant.RemainingSeconds, MouthPosition, Position.y, Spot.CrumbColor);
        }
    }

    private void WalkPath(float step)
    {
        Position = _route.Walk(Position, step, out float direction);

        if (direction != 0f)
        {
            Face(direction);
        }
    }

    private void Face(float direction)
    {
        float side = direction < 0f ? -1f : 1f;

        if (side * transform.localScale.x < 0f)
        {
            _body.Turn();
        }

        float size = _size * Mathf.Lerp(EmergeSize, 1f, _emergeRatio) * _evolution.SizeRatio;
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

        bool isAttached = Spot != null && _route.Points.Count == 0 && !_planner.IsCutOff(Spot);
        _sorting.sortingOrder = isAttached
            ? Spot.SortingOrder + Spot.FindSlotOrder(_slot)
            : _traffic.FindWalkingOrder(this) + (IsFlying ? FlyingOrderBoost : 0);
    }
}
