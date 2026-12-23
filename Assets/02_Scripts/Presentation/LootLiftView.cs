using System.Collections.Generic;
using UnityEngine;

// 통째로 들린 장물이 엔진의 드는 시간에 맞춰 들썩이고 행진해 구멍으로 미끄러지는 모습과, 받치는 개미의 자리를 맡는다.
public class LootLiftView : MonoBehaviour
{
    public const float TrampleSeconds = 1.2f; // 개미들이 달을 밟아 넣는 시간이다

    private const float GatherSeconds = 0.9f;
    private const float HeaveSeconds = 0.3f;
    private const float RiseSeconds = 0.15f;
    private const float TipSeconds = 0.5f;
    private const float RunSpeed = 7f;
    private const float ReturnSeconds = 0.6f; // 박자를 놓친 장물이 되돌아가는 시간이다
    private const float BridgeReturnSeconds = 2.2f; // 달은 먼 길을 다리까지 타고 되돌아간다
    private const float HeaveHeight = 0.08f;
    private const float CarryHeight = 0.36f; // 개미의 등 높이다
    private const float HeavedRatio = 0.5f; // 들썩이는 동안 미리 올라오는 만큼이다
    private const float RimSeconds = 0.12f; // 유저가 누른 장물이 구멍 턱에 걸리는 시간이다
    private const float RimDegrees = 5f;
    private const float StaggerDegrees = 11f; // 박자를 놓친 장물이 기우뚱하는 정도다
    private const float StepBackRatio = 0.75f; // 벌어진 구멍 반폭까지 넣은, 물러서는 거리다
    private const float StepBackGap = 0.35f;
    private const float ClimbSpeed = 14f;
    private const float PixelsPerUnit = 72f; // 1280x720 기준이다
    private const float SwayDegreesPerPixel = 0.7f;
    private const float CarriedShadowStrength = 0.75f;
    private const float FallingWidth = 0.62f; // 통로의 두 기둥 사이다
    private const float FallingLength = 1.3f;
    private const float FallingDegrees = 90f;
    private const int OrderPerUnit = 100;
    private const int CarriedOrderBoost = 60; // 가는 길의 개미보다 앞이고, 더 앞에 놓인 장물보다는 뒤다
    private const int HolderOrderGap = 3;
    private static readonly int s_shadeId = Shader.PropertyToID("_Shade");
    private static readonly int s_flashId = Shader.PropertyToID("_Flash");

    [SerializeField] private LootBiteView _loot;
    [SerializeField] private Transform _body;
    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private float[] _swayPixels = { 2f, 3f, 4f, 6f, 6f }; // LootKind 순서다

    private readonly List<HeistAntView> _holders = new();
    private MaterialPropertyBlock _properties;
    private HoleView _hole;
    private MoonBridgeView _bridge; // 하늘의 장물만 있다
    private BridgeRide _ride;
    private float _carriedRatio;
    private Color _shadowColor;
    private Vector2 _from;
    private Vector2 _to;
    private float _totalSeconds;
    private float _gatherSeconds;
    private float _elapsed;
    private float _width;
    private float _stepPhase;
    private bool _hasCarried;
    private float _joltHeight;
    private float _joltSquash;
    private bool _isReturning;
    private Vector3 _returnOffset;
    private Vector3 _returnScale;
    private float _returnDegrees;
    private MoonStomp _stomp;
    private Vector3 _restPosition;
    private Quaternion _restRotation;
    private Vector3 _restScale;

    public LootKind Kind => _loot.Loot.Kind;

    // 장물이 아직 하늘에 있다.
    public bool IsAloft => _bridge != null && (_ride == null || _ride.GroundRatio <= 0f);

    // 개미가 모두 모여 들어 올리기 시작했다.
    public bool HasGathered => _totalSeconds > 0f && _elapsed >= _gatherSeconds;

    // 개미가 장물과 한 몸으로 움직인다. 박자를 놓쳐 되돌아가는 동안도 그렇다.
    public bool IsCarried => HasGathered || _hasCarried;

    // 땅을 딛은 가장 앞줄 개미의 발 높이다. 먼지가 여기서 난다.
    public Vector2 FootPoint => (Vector2)transform.position + (Vector2.up * Rows.LowestY);

    // 들던 장물이 이번 프레임에 제자리에 내려앉았다.
    public bool HasSettled { get; private set; }

    // 모이는 개미가 다리를 타고 와야 한다.
    public bool IsGatheringOnBridge => _ride != null && !IsCarried;

    // 땅 위를 나아가고 있다. 박자를 기다리느라 멈춘 동안은 아니다.
    public bool IsMarching => HasHeaved && TipRatio <= 0f && !IsAloft
        && _loot.Loot.IsBeingLifted && _loot.Loot.StepSeconds > 0d;

    private HolderRows Rows => new(_width, _holders.Count);

    private bool HasHeaved => _elapsed >= _gatherSeconds + HeaveSeconds;

    private float BackSeconds => _ride == null ? ReturnSeconds : BridgeReturnSeconds;

    private float TipRatio => _totalSeconds > 0f
        ? Mathf.Clamp01((_elapsed - (_totalSeconds - TipSeconds)) / TipSeconds)
        : 0f;

    // 달이 다 들어가고도 구멍에 걸려 있다.
    public bool IsTrampled => Kind == LootKind.Moon && _loot.Loot.RemainingPieces == 0;

    private bool IsStomping => IsTrampled && _stomp.IsStomping;

    // 유저가 누르지 않고 저절로 드는 장물은 걸리지 않는다.
    private bool IsCaughtOnRim => _loot.Loot.IsBeatLift || _loot.Loot.IsMarked;

    private float RimRatio => RimSeconds / (TipSeconds * (1f - HoleSlide.StartRatio));

    // 0이면 구멍 앞이고 1이면 다 잠겼다. HoleSlide.EnterRatio에서 처진 끝이 구멍에 들어선다.
    private float SlideRatio
    {
        get
        {
            float slide = Mathf.Clamp01((TipRatio - HoleSlide.StartRatio) / (1f - HoleSlide.StartRatio));

            if (Kind == LootKind.Moon)
            {
                return IsTrampled
                    ? Mathf.Lerp(HoleSlide.EnterRatio, 1f, _stomp.Depth)
                    : slide * HoleSlide.EnterRatio;
            }

            if (!IsCaughtOnRim)
            {
                return slide;
            }

            float moving = 1f - RimRatio;

            return slide < HoleSlide.EnterRatio * moving
                ? slide / moving
                : Mathf.Max(HoleSlide.EnterRatio, (slide - RimRatio) / moving);
        }
    }

    private int BaseOrder
    {
        get
        {
            if (TipRatio > 0f)
            {
                return HoleView.SinkingOrder;
            }

            int order = -Mathf.RoundToInt(transform.position.y * OrderPerUnit)
                + (_bridge != null ? LootBiteView.SkyOrderBoost : 0);

            return HasGathered ? order + CarriedOrderBoost : order;
        }
    }

    private void Awake()
    {
        _properties = new MaterialPropertyBlock();
        _shadowColor = _shadow.color;
        _restPosition = _body.localPosition;
        _restRotation = _body.localRotation;
        _restScale = _body.localScale;
    }

    public void Begin(HoleView hole) => _hole = hole;

    // 하늘에 떠 있는 동안에는 땅 그림자가 없다.
    public void UseBridge(MoonBridgeView bridge)
    {
        _bridge = bridge;
        ShowShadow(0f);
    }

    // 개미보다 먼저 부른다. 이번 프레임의 장물 자리를 정해야 개미가 그 밑에 선다.
    public void Follow()
    {
        Loot loot = _loot.Loot;
        HasSettled = false;

        if (loot.RemainingPieces == 0)
        {
            return;
        }

        if (!loot.IsBeingLifted)
        {
            PutDown();
            return;
        }

        if (_totalSeconds == 0f)
        {
            _totalSeconds = (float)loot.LiftSeconds;
            _gatherSeconds = loot.IsBeatLift
                ? (float)LiftYard.GetLeadSeconds(loot.Kind) - HeaveSeconds
                : GatherSeconds;
            _body.SetLocalPositionAndRotation(_restPosition, _restRotation);
            _width = _loot.RemainingSize.x;
            _from = transform.position;
            _to = _hole.FindTipPoint(_width);
            _ride = _bridge == null ? null : new BridgeRide(_bridge, _to);
            _ride?.Move(0f, 0f);
        }

        _elapsed = _totalSeconds - (float)loot.LiftRemainingSeconds;

        if (HasGathered)
        {
            ShowCarried();
        }
        else if (_hasCarried)
        {
            GoBack();
        }
    }

    // 박자를 맞추면 번쩍이며 눌렸다 튄다. 매 프레임 부른다.
    public void Jolt(float height, float squash, float flash)
    {
        _joltHeight = height;
        _joltSquash = squash;
        ApplyShading(s_flashId, flash);
    }

    // 달을 다 든 뒤 통로가 부른다. 0에서 1까지 밟아 넣는다.
    public void Trample(float ratio)
    {
        _stomp = new MoonStomp(ratio);
        float shake = IsStomping ? RimDegrees * (1f - _stomp.Hop) * _stomp.Hop : 0f;
        ShowTipping(transform.position, shake);
    }

    // 총공격이 들던 장물을 내려놓게 했다. 원래 자리로 돌아가고, 다음 들기는 처음부터 받는다.
    private void PutDown()
    {
        if (_totalSeconds > 0f)
        {
            _totalSeconds = 0f;
            _elapsed = 0f;
            _holders.Clear();
            Jolt(0f, 0f, 0f);
        }

        if (_hasCarried)
        {
            GoBack();
            _elapsed += Time.deltaTime;
        }
    }

    // 구멍에 기울던 중이었어도 그 모습에서 이어 돌아가게 지금의 몸을 기억한다.
    private void StartReturn()
    {
        _isReturning = true;
        _returnOffset = _body.localPosition - _restPosition;
        _returnScale = _body.localScale;
        _returnDegrees = Mathf.DeltaAngle(_ride == null ? 0f : _ride.Degrees, _body.localEulerAngles.z);
        _art.maskInteraction = SpriteMaskInteraction.None;
        ApplyShading(s_shadeId, 0f);
    }

    // 박자를 놓치면 기우뚱한 뒤 순간이동하지 않고 왔던 길로 되돌아가 내려앉는다.
    private void GoBack()
    {
        if (!_isReturning)
        {
            StartReturn();
        }

        float left = 1f - Mathf.SmoothStep(0f, 1f, _elapsed / BackSeconds);
        float ratio = _carriedRatio * left;
        transform.position = _ride == null ? Vector2.Lerp(_from, _to, ratio) : _ride.Move(ratio, left);
        float degrees = ((StaggerDegrees * Mathf.Sin(_elapsed / BackSeconds * Mathf.PI * 2f)) + _returnDegrees) * left;
        degrees += _ride == null ? 0f : _ride.Degrees;
        _body.localPosition = _restPosition + (_returnOffset * left);
        _body.localScale = Vector3.Lerp(_restScale, _returnScale, left);
        _body.localRotation = _restRotation * Quaternion.Euler(0f, 0f, degrees);
        _art.sortingOrder = BaseOrder;
        ShowShadow(_ride == null ? 1f : _ride.GroundRatio);

        if (left <= 0f)
        {
            ShowResting();
        }
    }

    private void ShowResting()
    {
        _hasCarried = false;
        _isReturning = false;
        HasSettled = true;
        _carriedRatio = 0f;
        _art.sortingOrder = _loot.SortingOrder;
        transform.position = _from;
        _body.localPosition = _restPosition;
        _body.localRotation = _restRotation;
        _body.localScale = _restScale;
        _art.maskInteraction = SpriteMaskInteraction.None;
        ShowShadow(_ride == null ? 1f : 0f);
        ApplyShading(s_shadeId, 0f);
    }

    public void Join(HeistAntView ant)
    {
        if (!_holders.Contains(ant))
        {
            _holders.Add(ant);
        }
    }

    // 모이는 동안은 달려가고, 그 뒤에는 장물과 한 몸으로 움직인다.
    public Vector2 MoveHolder(HeistAntView ant, Vector2 position, float deltaSeconds)
    {
        Vector2 hold = FindHold(ant);

        if (IsTrampled)
        {
            return Vector2.MoveTowards(position, hold, ClimbSpeed * deltaSeconds);
        }

        if (IsCarried)
        {
            return hold;
        }

        return Vector2.MoveTowards(
            position, hold, CalculateGatherStep(Vector2.Distance(position, hold), deltaSeconds));
    }

    public Vector2 FindHold(HeistAntView ant)
    {
        int index = _holders.IndexOf(ant);

        if (IsStomping && index < MoonStomp.AntCount)
        {
            return _stomp.FindPoint(index, _loot.RemainingCenter, _loot.RemainingSize * (_body.localScale.x * 0.5f));
        }

        HolderRows rows = Rows;
        Vector2 offset = rows.FindOffset(index);
        Vector2 ground = (Vector2)transform.position + offset;

        // 손을 뗀 개미는 벌어진 구멍 위에 떠 있지 않게 물러선다.
        if (IsTrampled)
        {
            float edge = _hole.Area.center.x + (_hole.Area.width * StepBackRatio);
            ground.x = Mathf.Max(ground.x, edge + (index % 3 * StepBackGap));
        }

        if (_ride == null || _ride.GroundRatio >= 1f)
        {
            return ground;
        }

        // 좁은 다리에서는 밑에 다 못 붙은 개미가 바깥에 겹치지 않고 두 줄로 앞장서 끈다.
        int pullerIndex = index - (rows.ColumnCount * 2);
        Vector2 onPath = pullerIndex < 0 ? _ride.FindHold(offset) : _ride.FindPull(pullerIndex, _width * 0.5f);

        return Vector2.Lerp(onPath, ground, _ride.GroundRatio);
    }

    // 아무리 멀어도 들썩이기 전에 닿을 만큼 달린다.
    public float CalculateGatherStep(float length, float deltaSeconds)
    {
        float neededSpeed = length / (_gatherSeconds - _elapsed + deltaSeconds);

        return Mathf.Max(RunSpeed, neededSpeed) * deltaSeconds;
    }

    // 들썩일 때 모두의 걸음을 처음으로 맞춰, 행진하는 동안 다리가 같은 박자로 움직인다.
    public void PoseHolder(AntBodyView body, bool isMoving)
    {
        if (IsStomping || _joltHeight > 0f)
        {
            body.Heave(IsStomping ? _stomp.Hop : 0f);
        }
        else if (HasGathered && !HasHeaved)
        {
            body.Heave(CalculateHeave());
            body.AlignSteps();
        }
        else if (isMoving)
        {
            body.Walk();
        }

        _stepPhase = body.StepPhase;
    }

    public int FindHolderOrder(HeistAntView ant)
    {
        int index = _holders.IndexOf(ant);

        if (IsStomping && index < MoonStomp.AntCount)
        {
            return BaseOrder + HolderOrderGap + index;
        }

        int depth = HolderOrderGap + Rows.FindLayer(index);

        return BaseOrder + (HolderRows.IsFront(index) ? depth : -depth);
    }

    // 통로에 세로로 들어맞는 배율과 그때 길이의 절반이다. 화면이 멀어지면 통로가 그 비율만큼 커진다.
    public (float Scale, float HalfLength) FitInPassage(float passageRatio)
    {
        Vector2 size = _loot.RemainingSize;
        float scale = Mathf.Min(1f, FallingWidth * passageRatio / size.y, FallingLength * passageRatio / size.x);

        return (scale, size.x * scale * 0.5f);
    }

    // 구멍에 들어간 쪽을 아래로 하고 통로를 떨어지는 모습이다. 받는 자리는 남은 부분의 가운데다.
    public void ShowFalling(Vector2 center, float scale, int sortingOrder)
    {
        var rotation = Quaternion.Euler(0f, 0f, FallingDegrees);
        _shadow.enabled = false;
        _art.sortingOrder = sortingOrder;
        ApplyShading(s_shadeId, 0f);
        ApplyShading(s_flashId, 0f);
        _body.localScale = new Vector3(scale, scale, 1f);
        Vector2 offset = rotation * (_loot.RemainingCenterInBody * scale);
        _body.SetPositionAndRotation(center - offset, rotation);
    }

    // 하나, 둘에 한 번씩 0에서 1로 올랐다 내려온다.
    private float CalculateHeave()
    {
        float progress = Mathf.Clamp01((_elapsed - _gatherSeconds) / HeaveSeconds);

        return Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 2f));
    }

    private void ShowCarried()
    {
        _hasCarried = true;
        _isReturning = false;
        float marchStart = _gatherSeconds + HeaveSeconds;
        float marchSeconds = Mathf.Max(0.01f, _totalSeconds - TipSeconds - marchStart);
        float march = Mathf.Clamp01((_elapsed - marchStart) / marchSeconds);
        float rise = Mathf.SmoothStep(0f, 1f, (_elapsed - marchStart) / RiseSeconds);
        _carriedRatio = Mathf.Lerp(march, Mathf.SmoothStep(0f, 1f, march), 0.5f);
        float heaved = Mathf.Clamp01((_elapsed - _gatherSeconds) / HeaveSeconds);
        float raised = Mathf.Lerp(heaved * HeavedRatio, 1f, rise);
        transform.position = _ride == null
            ? Vector2.Lerp(_from, _to, _carriedRatio)
            : _ride.Move(_carriedRatio, raised);
        float slope = _ride == null ? 0f : _ride.Degrees;

        float swayStrength = rise * (1f - Mathf.Clamp01(TipRatio / HoleSlide.StartRatio));
        float sway = Mathf.Sin(_stepPhase * Mathf.PI) * swayStrength * _swayPixels[(int)SideLoot.GetHome(Kind)];
        float height = (CarryHeight * raised) + (CalculateHeave() * HeaveHeight)
            + (Mathf.Abs(sway) / PixelsPerUnit) + _joltHeight;
        Vector2 up = Quaternion.Euler(0f, 0f, slope) * Vector2.up;
        Vector2 carried = (Vector2)transform.position + (up * height);
        ShowTipping(carried, slope + (sway * SwayDegreesPerPixel));
        float groundRatio = _ride == null ? 1f : _ride.GroundRatio;
        ShowShadow(Mathf.Lerp(1f, CarriedShadowStrength, rise) * (1f - TipRatio) * groundRatio);
        _art.sortingOrder = BaseOrder;
    }

    // 구멍 쪽이 먼저 처지고, 구멍 한가운데에 들어선 뒤 빠져 내려간다.
    private void ShowTipping(Vector2 carried, float swayDegrees)
    {
        float slide = SlideRatio;
        float tip = Mathf.SmoothStep(0f, 1f, TipRatio / HoleSlide.StartRatio);
        // 턱에 걸린 동안 한 번 덜컥거린다.
        bool isOnRim = !IsTrampled && slide == HoleSlide.EnterRatio;
        swayDegrees += isOnRim ? RimDegrees * Mathf.Sin(_elapsed / RimSeconds * Mathf.PI * 2f) : 0f;
        Vector2 middle = _loot.RemainingCenterInBody;
        Vector2 carriedCenter = carried + (Vector2)(Quaternion.Euler(0f, 0f, swayDegrees) * middle);
        HoleSlide pose = new(_hole, _loot.RemainingSize, Kind == LootKind.Moon, tip, slide, carriedCenter);
        var rotation = Quaternion.Euler(0f, 0f, swayDegrees + pose.Degrees);
        Vector2 offset = rotation * (middle * pose.Scale);
        _body.SetPositionAndRotation(pose.Center - offset, rotation);
        _body.localScale = new Vector3(pose.Scale * (1f + (_joltSquash * 0.6f)), pose.Scale * (1f - _joltSquash), 1f);
        ApplyShading(s_shadeId, slide * slide);

        if (slide > 0f)
        {
            _art.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        if (TipRatio > 0f && SideLoot.GetHome(Kind) >= LootKind.Watermelon)
        {
            _hole.Widen();
        }
    }

    private void ShowShadow(float strength) => _shadow.color = _shadowColor * new Color(1f, 1f, 1f, strength);

    private void ApplyShading(int propertyId, float strength)
    {
        _art.GetPropertyBlock(_properties);
        _properties.SetFloat(propertyId, strength);
        _art.SetPropertyBlock(_properties);
    }
}
