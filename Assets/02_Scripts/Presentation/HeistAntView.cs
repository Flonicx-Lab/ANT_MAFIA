using UnityEngine;
using UnityEngine.Rendering;

// 새 엔진의 개미 한 마리를 상태에 맞는 자리로 걷게 하고 깨물고 놓는 때를 몸에 전한다.
public class HeistAntView : MonoBehaviour
{
    private const float DashSpeed = 8f;
    private const float SkyDashSpeed = 26f; // 달의 구역은 화면이 세 배 멀어, 화면에서는 DashSpeed와 같다
    private const float BiteDepth = 0.04f;
    private const float TouchDistance = 0.08f;
    private const float TiltSpeed = 540f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SortingGroup _sorting;
    [SerializeField] private AntWings _wings; // 날개개미만 있다
    [SerializeField] private AntEvolutionView _evolution;
    [SerializeField] private AntGearView _gear;
    [SerializeField] private AntCapoView _capo;
    [SerializeField] private AntBruiseView _bruise;
    [SerializeField] private float _size = 1f; // 일개미가 1이다
    [SerializeField] private Vector2 _mouthOffset = new(0.37f, 0.275f); // 발 가운데 바닥에서 벌린 턱 사이까지다

    private readonly AntRoute _route = new();
    private AntTraffic _traffic;
    private AntPathPlanner _planner;
    private int _lane;
    private AntGlide _glide;
    private AntPace _pace;
    private AntDrop _drop;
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
    public bool IsDropping => _drop.IsDropping;
    public bool IsFlying => _wings != null && _wings.IsFlying;
    public bool IsAttached => Spot != null && _route.Points.Count == 0 && !_planner.IsCutOff(Spot);
    public AntEvolution ShownEvolution => _evolution.Shown;
    public bool IsCapo => _capo.IsShown;
    public float BodyLift => _wings != null ? _wings.Height * transform.localScale.y : 0f;

    // 다른 개미가 비워 주는 몸의 크기다. 막 간부가 된 개미만 크다.
    public float BodyRatio => _capo.BodyRatio;

    // 일을 멈추고 바라볼 곳이다. 일하는 중이면 null이다.
    public Vector2? Watched { get; set; }

    // 총공격에 나가면 설 자리를 묻는 곳이다.
    public TurfFightView Fight { private get; set; }

    // 비켜서기 전, 걷는 길 위의 발 자리다.
    public Vector2 Foot => Position;
    // 비켜선 만큼이다. 걷는 길과 도착 시각에는 들어가지 않는다.
    public Vector2 Dodge { get; set; }
    public bool IsOnBridge { get; private set; }
    public bool IsWalking => Ant.State is AntState.Returning or AntState.Carrying && _route.Points.Count > 0;
    public float RemainingLength => _route.CalculateLength(Position);

    // 엔진은 이미 받았지만 화면에서는 아직 입에 문 돈이다.
    public decimal ArrivingAmount => IsDropping && _cargo.IsHeld ? _cargo.Amount : 0m;

    public Vector2 MouthPosition => transform.TransformPoint(_mouthOffset);

    private Vector2 Position { get; set; }
    private float SizeRatio => _evolution.SizeRatio * _capo.SizeRatio;

    private float Facing => Spot != null && Spot.IsRightSide(_slot) ? -1f : 1f;

    // 새 개미는 구멍 속에서 뛰어나온 뒤 걷는다.
    public void Begin(ColonyAnt ant, CrumbView crumbs, AntTraffic traffic)
    {
        Ant = ant;
        _chew = new AntChew(_body, crumbs);
        _traffic = traffic;
        Hole = traffic.FirstHole;
        _lane = traffic.Ants.Count;
        _planner = new AntPathPlanner(_route, traffic, _lane, _wings != null);
        _pace = new AntPace(_lane);
        _pace.Restart(ant.RemainingSeconds);
        _shownState = ant.State;
        _evolution.Restore(ant.Evolution);
        _capo.Restore(ant.IsCapo);
        Position = Hole.PickEmergePoint();
        _cargo = new AntCargo(_body, _gear);
        _glide = new AntGlide(_body, _size);
        _drop = new AntDrop(_body, _glide, _cargo);
        _glide.PlaceAt(Position);
        _glide.EmergeFrom(Hole.transform.position);
    }

    public void PutOnHat() => _capo.PutOnHat();

    public void Startle() => _body.Startle();

    // 이어 연 판에서만 부른다. 잡아 둔 길의 그만큼을 이미 걸은 것으로 옮긴다.
    public void SkipAhead(float pathRatio)
    {
        _glide.SkipEmerging();
        WalkPath(RemainingLength * pathRatio);
        _glide.PlaceAt(Position);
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

    // 놀이판에서 빠질 때 맡아 둔 자리를 모두 비운다.
    // 놓던 조각은 마저 놓는다. 꿀단지개미가 받기로 한 짐이 오지 않으면 배를 쏟지 못하고 멈춘다.
    public void LeaveCrew()
    {
        LeaveSpot();

        if (IsDropping)
        {
            _drop.Finish(this);
        }

        _cargo.Abandon();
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
            _pace.Restart(Ant.RemainingSeconds);
        }
    }

    public void Follow(float deltaSeconds)
    {
        IsOnBridge = _traffic.IsOnBridge(Position);
        _pace.Observe(Ant.RemainingSeconds, deltaSeconds);
        _body.Rhythm = Ant.State == AntState.Lifting ? 1f : _pace.Rhythm; // 함께 들 때는 발을 맞춘다
        _body.Stand();

        switch (Ant.State)
        {
            case AntState.Returning when IsDropping:
                Position = _drop.Follow(this, deltaSeconds);
                break;
            case var _ when _lift != null:
                FollowLift(deltaSeconds);
                break;
            case var _ when Watched.HasValue:
                Position = Hole.StepOff(Position, deltaSeconds);
                Face(Watched.Value.x - Position.x);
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
            case AntState.Waiting:
                FollowSlot(deltaSeconds, _glide.Side);
                break;
            case AntState.Fighting:
                Position = Fight.Follow(this, _glide, _body);
                break;
        }
    }

    // 모두의 비켜설 자리가 정해진 뒤에 몸을 옮긴다. 다리는 실제로 나아간 만큼 움직인다.
    public void Present(float deltaSeconds)
    {
        // 카드를 고르고 난 첫 프레임처럼 시간이 흐르지 않았으면 그대로 둔다.
        if (deltaSeconds <= 0f)
        {
            return;
        }

        _capo.Follow(deltaSeconds);
        _bruise.Follow(deltaSeconds, Ant.IsBruised, IsWalking);
        transform.rotation = _traffic.FindTilt(this, TiltSpeed * deltaSeconds);
        Glide(deltaSeconds);
        Vector2 movement = _glide.LocalMovement;

        if (_wings != null)
        {
            // 함께 들거나 장물을 걸칠 때는 남은 길이 있어도 내려앉는다.
            bool isGrounded = Ant.State == AntState.Lifting || _evolution.IsPuttingOn;
            _wings.Follow(deltaSeconds, isGrounded ? 0f : RemainingLength);
        }

        // 바퀴 신발을 차면 빈 입으로 돌아갈 때 다리를 멈추고 미끄러진다.
        bool isGliding = _gear.HasShoes && Ant.State == AntState.Returning && !IsDropping;
        _body.Advance(deltaSeconds, IsFlying || isGliding ? Vector2.zero : movement);
        FollowEvolution(deltaSeconds);
        ApplyOrder();
        _body.ShowShadow(!_traffic.IsAloft(this) && !_glide.IsEmerging);
    }

    // 다리와 들린 장물에서는 발이 떨어지지 않게 붙고, 땅에서는 관성 있게 걷는다.
    private void Glide(float deltaSeconds)
    {
        _glide.MoveTo(Position, deltaSeconds);

        if ((IsOnBridge && !IsFlying) || (_lift != null && _lift.IsCarried))
        {
            _glide.Ride(Dodge, deltaSeconds, SizeRatio);
            return;
        }

        _glide.Follow(_route, Dodge, deltaSeconds, SizeRatio);
    }

    // 엔진은 짐이 구멍에 들어갈 때 진화시키지만, 장물은 조각이 입을 떠난 뒤에 걸친다.
    private void FollowEvolution(float deltaSeconds)
    {
        if (!_cargo.IsHeld)
        {
            _evolution.PutOn(Ant.Evolution, Ant.RemainingSeconds);
        }

        _evolution.Follow(deltaSeconds, Ant.State);
    }

    private void ApplyStateChange(AntState previous)
    {
        // 놓는 도중에 다음 일이 시작되면 남은 동작만 줄이고 조각은 반드시 구멍에 넣는다.
        if (IsDropping)
        {
            _drop.Finish(this);
        }

        if (previous == AntState.Biting && Ant.State == AntState.Carrying)
        {
            TearOff();
        }

        if (Ant.State == AntState.Fighting)
        {
            _cargo.Abandon();
        }
        else if (_cargo.IsHeld && Ant.State is not (AntState.Carrying or AntState.Queuing))
        {
            StartDrop();
        }

        if (Ant.State == AntState.Biting)
        {
            _chew.Reset();
        }

        // 들기가 끝난 장물은 곧 없어진다. 달은 구멍에 걸려 있어 마저 밟는다.
        _lift = _lift != null && _lift.IsTrampled ? _lift : null;

        if (Ant.State is AntState.Lifting or AntState.Fighting)
        {
            _body.SetMouthOpen(false);
            LeaveSpot();
        }
    }

    private void TearOff()
    {
        Vector2 mouth = _planner.IsCutOff(Spot) ? Spot.FindContact(_slot) : MouthPosition;
        _cargo.Take(Ant, Spot, Hole);
        bool isRightSlot = Spot != null && Spot.IsRightSide(_slot);

        _chew.Tear(Spot, mouth, Position.y, _gear.HasTeeth ? Facing : 0f);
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

        _cargo.Settle(Ant.PaidAmount);
        HoneyPotAntView receiver = _traffic.FindReceiver(Hole);
        Hole = receiver == null ? _traffic.FindOpenHole(Hole) : Hole;
        _drop.Start(Hole, receiver, Ant.RemainingSeconds);
        _route.Clear();
    }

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

        // 다리로 가는 길은 다리 모양 그대로여야 한다.
        if (!IsOnBridge && !Spot.IsInSky)
        {
            _route.RoundCorners(Position);
        }
    }

    private Vector2 CalculateStandPoint()
    {
        float size = _size * _capo.SizeRatio;
        float reach = (_mouthOffset.x * size) - BiteDepth;
        Vector2 stand = Spot.FindContact(_slot) - new Vector2(reach * Facing, _mouthOffset.y * size);

        return _planner.IsCutOff(Spot) ? _planner.FindWaitPoint(Position) : stand;
    }

    // 엔진이 정한 남은 시간에 딱 맞게 도착한다.
    private void FollowWalk(float deltaSeconds)
    {
        // 늦은 만큼은 남은 시간으로 다시 나눠 걷는다.
        if (_evolution.IsPuttingOn && Ant.State == AntState.Returning)
        {
            _evolution.Pose();
            return;
        }

        if (_route.Points.Count == 0)
        {
            return;
        }

        if (Spot != null)
        {
            _planner.RefreshApproach(this, CalculateStandPoint());
        }

        WalkPath(_pace.CalculateStep(RemainingLength, deltaSeconds));
        _body.Walk();
    }

    // 닿으면 그쪽을 보며 몸을 조금씩 움직인다.
    private void FollowSlot(float deltaSeconds, float facing)
    {
        float length = RemainingLength;
        WalkPath(AntPace.CalculateQueueStep(length, deltaSeconds));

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
        // 하늘의 장물은 몸이 겉에 닿은 뒤부터 깨무는 시간이 흐른다.
        Ant.IsOutOfReach = Spot.IsInSky;

        if (_route.Points.Count > 0)
        {
            WalkPath((Spot.IsInSky ? SkyDashSpeed : DashSpeed) * deltaSeconds);
            _body.Walk();
            return;
        }

        Position = Vector2.MoveTowards(Position, CalculateStandPoint(), DashSpeed * deltaSeconds);
        Face(_planner.IsCutOff(Spot) ? 1f : Facing);

        bool isTouching = _glide.IsNear(Position + Dodge, TouchDistance);

        if (Spot.IsLanded && isTouching && !_planner.IsCutOff(Spot))
        {
            Ant.IsOutOfReach = false;
            _chew.Advance(Ant.RemainingSeconds, MouthPosition, Position.y, Spot.CrumbColor);
            Spot.Push(_chew.Push * Facing);
        }
    }

    private void WalkPath(float step)
    {
        // 구멍에서 다 나온 뒤 걷는다. 늦은 만큼은 남은 시간으로 다시 나눠 걷는다.
        if (_glide.IsEmerging)
        {
            return;
        }

        Position = _route.Walk(Position, step, out float direction);

        if (direction != 0f)
        {
            Face(direction);
        }
    }

    private void Face(float direction) => _glide.Face(direction);

    // 장물에 붙어 있으면 그 장물 앞에, 아니면 발 높이 순서로 그린다.
    private void ApplyOrder()
    {
        if (_lift != null && _lift.IsCarried)
        {
            _sorting.sortingOrder = _lift.FindHolderOrder(this);
            return;
        }

        _sorting.sortingOrder = _traffic.FindOrder(this, _slot) + Mathf.Max(_capo.OrderBoost, _cargo.OrderBoost);
    }
}
