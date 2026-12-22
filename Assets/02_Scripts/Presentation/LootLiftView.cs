using System.Collections.Generic;
using UnityEngine;

// 통째로 들린 장물이 엔진의 드는 시간에 맞춰 들썩이고 행진해 구멍으로 미끄러지는 모습과, 받치는 개미의 자리를 맡는다.
public class LootLiftView : MonoBehaviour
{
    private const float GatherSeconds = 0.9f;
    private const float HeaveSeconds = 0.3f;
    private const float RiseSeconds = 0.15f;
    private const float TipSeconds = 0.5f;
    private const float RunSpeed = 7f;
    private const float ReturnSeconds = 0.6f; // 박자를 놓친 달이 다리를 타고 되돌아가는 시간이다
    private const float HeaveHeight = 0.08f;
    private const float CarryHeight = 0.36f; // 개미의 등 높이다
    private const float HeavedRatio = 0.5f; // 들썩이는 동안 미리 올라오는 만큼이다
    private const float TipDegrees = 36f;
    private const float SlideDegrees = 62f;
    private const float SlideStartRatio = 0.35f;
    private const float EnterRatio = 0.4f;
    private const float EntryLengthRatio = 0.2f; // 처진 끝이 먼저 잠겨 장물이 구멍 위로 솟지 않게 한다
    private const float PixelsPerUnit = 72f; // 1280x720 기준이다
    private const float SwayDegreesPerPixel = 0.7f;
    private const float CarriedShadowStrength = 0.75f;
    private const float FallingWidth = 0.62f; // 통로의 두 기둥 사이다
    private const float FallingLength = 1.3f;
    private const float FallingDegrees = 90f;
    private const int OrderPerUnit = 100;
    private const int CarriedOrderBoost = 60; // 가는 길의 개미보다 앞이고, 더 앞에 놓인 장물보다는 뒤다
    private const int HolderOrderGap = 3;
    private const float HolderGap = 0.5f;
    private const float HolderStagger = 0.22f;
    private const float FrontRowY = -0.1f;
    private const float BackRowY = 0.2f;
    private const float LayerGap = 0.16f;
    private static readonly int s_shadeId = Shader.PropertyToID("_Shade");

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
    private float _elapsed;
    private float _width;
    private float _stepPhase;
    private bool _hasCarried;
    private Vector3 _restPosition;
    private Quaternion _restRotation;
    private Vector3 _restScale;

    public LootKind Kind => _loot.Loot.Kind;

    // 장물이 아직 하늘에 있다.
    public bool IsAloft => _bridge != null && (_ride == null || _ride.GroundRatio <= 0f);

    // 개미가 모두 모여 들어 올리기 시작했다.
    public bool HasGathered => _elapsed >= GatherSeconds;

    // 모이는 개미가 다리를 타고 와야 한다.
    public bool IsGatheringOnBridge => _ride != null && !HasGathered;

    private bool HasHeaved => _elapsed >= GatherSeconds + HeaveSeconds;

    private float TipRatio => Mathf.Clamp01((_elapsed - (_totalSeconds - TipSeconds)) / TipSeconds);

    private float SlideRatio => Mathf.Clamp01((TipRatio - SlideStartRatio) / (1f - SlideStartRatio));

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

        if (!loot.IsBeingLifted || loot.RemainingPieces == 0)
        {
            return;
        }

        if (_totalSeconds == 0f)
        {
            _totalSeconds = (float)loot.LiftSeconds;
            _width = _loot.RemainingSize.x;
            _from = transform.position;
            _to = _hole.FindTipPoint(_width);
            _ride = _bridge == null ? null : new BridgeRide(_bridge, _loot, _to);
            _ride?.Move(0f);
        }

        _elapsed = _totalSeconds - (float)loot.LiftRemainingSeconds;

        if (HasGathered)
        {
            ShowCarried();
        }
        else if (_hasCarried)
        {
            // 박자를 놓치면 처음 자리에 내려놓고 다시 든다.
            ShowResting();
        }

        if (_ride != null && !HasGathered && _carriedRatio > 0f)
        {
            RideBack();
        }
    }

    // 하늘의 장물은 순간이동하지 않고 왔던 길로 되돌아간다.
    private void RideBack()
    {
        float left = 1f - Mathf.SmoothStep(0f, 1f, _elapsed / ReturnSeconds);
        transform.position = _ride.Move(_carriedRatio * left);
        _art.sortingOrder = BaseOrder;
        ShowShadow(_ride.GroundRatio);

        if (left <= 0f)
        {
            _carriedRatio = 0f;
        }
    }

    private void ShowResting()
    {
        _hasCarried = false;
        _art.sortingOrder = _loot.SortingOrder;
        transform.position = _from;
        _body.localPosition = _restPosition;
        _body.localRotation = _restRotation;
        _body.localScale = _restScale;
        _art.maskInteraction = SpriteMaskInteraction.None;
        ShowShadow(_ride == null ? 1f : 0f);
        ApplyShade(0f);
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

        if (HasGathered)
        {
            return hold;
        }

        return Vector2.MoveTowards(
            position, hold, CalculateGatherStep(Vector2.Distance(position, hold), deltaSeconds));
    }

    public Vector2 FindHold(HeistAntView ant)
    {
        int index = _holders.IndexOf(ant);
        float groundRatio = _ride == null ? 1f : _ride.GroundRatio;
        Vector2 ground = (Vector2)transform.position + FindHoldOffset(index);

        return groundRatio >= 1f
            ? ground
            : Vector2.Lerp(_ride.FindHold(index, _holders.Count), ground, groundRatio);
    }

    // 아무리 멀어도 들썩이기 전에 닿을 만큼 달린다.
    public float CalculateGatherStep(float length, float deltaSeconds)
    {
        float neededSpeed = length / (GatherSeconds - _elapsed + deltaSeconds);

        return Mathf.Max(RunSpeed, neededSpeed) * deltaSeconds;
    }

    // 들썩일 때 모두의 걸음을 처음으로 맞춰, 행진하는 동안 다리가 같은 박자로 움직인다.
    public void PoseHolder(AntBodyView body, bool isMoving)
    {
        if (HasGathered && !HasHeaved)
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
        int depth = HolderOrderGap + FindLayer(index);
        // 하늘에서 온 장물은 다리에서 끄는 개미만 앞에 둔다. 남은 조각이 얇아 땅에서도 받치는 개미에 묻힌다.
        bool isInFront = _ride == null ? IsFront(index) : IsAloft && _ride.IsInFront(index, _holders.Count);

        return BaseOrder + (isInFront ? depth : -depth);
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
        ApplyShade(0f);
        _body.localScale = new Vector3(scale, scale, 1f);
        Vector2 offset = rotation * (_loot.RemainingCenterInBody * scale);
        _body.SetPositionAndRotation(center - offset, rotation);
    }

    private static bool IsFront(int index) => index % 2 == 0;

    private int CountColumns() => Mathf.Max(2, Mathf.FloorToInt(_width / HolderGap));

    private int FindLayer(int index) => index / 2 / CountColumns();

    // 앞뒤로 번갈아 서고, 한 줄이 장물 폭을 채우면 바깥에 겹을 더한다.
    private Vector2 FindHoldOffset(int index)
    {
        int columns = CountColumns();
        int layer = FindLayer(index);
        int sideCount = (_holders.Count + (IsFront(index) ? 1 : 0)) / 2;
        int rowCount = Mathf.Min(columns, sideCount - (layer * columns));
        float x = ((index / 2 % columns) - ((rowCount - 1) * 0.5f)) * HolderGap;
        float stagger = layer % 2 == 0 ? HolderStagger : 0f;

        return IsFront(index)
            ? new Vector2(x - stagger, FrontRowY - (layer * LayerGap))
            : new Vector2(x + stagger, BackRowY + (layer * LayerGap));
    }

    // 하나, 둘에 한 번씩 0에서 1로 올랐다 내려온다.
    private float CalculateHeave()
    {
        float progress = Mathf.Clamp01((_elapsed - GatherSeconds) / HeaveSeconds);

        return Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 2f));
    }

    private void ShowCarried()
    {
        _hasCarried = true;
        float marchStart = GatherSeconds + HeaveSeconds;
        float marchSeconds = Mathf.Max(0.01f, _totalSeconds - TipSeconds - marchStart);
        float march = Mathf.Clamp01((_elapsed - marchStart) / marchSeconds);
        float rise = Mathf.SmoothStep(0f, 1f, (_elapsed - marchStart) / RiseSeconds);
        _carriedRatio = Mathf.Lerp(march, Mathf.SmoothStep(0f, 1f, march), 0.5f);
        transform.position = _ride == null ? Vector2.Lerp(_from, _to, _carriedRatio) : _ride.Move(_carriedRatio);

        float swayStrength = rise * (1f - Mathf.Clamp01(TipRatio / SlideStartRatio));
        float sway = Mathf.Sin(_stepPhase * Mathf.PI) * swayStrength * _swayPixels[(int)SideLoot.GetHome(Kind)];
        float heaved = Mathf.Clamp01((_elapsed - GatherSeconds) / HeaveSeconds);
        float raised = Mathf.Lerp(heaved * HeavedRatio, 1f, rise);
        float height = (CarryHeight * raised) + (CalculateHeave() * HeaveHeight) + (Mathf.Abs(sway) / PixelsPerUnit);
        Vector2 carried = (Vector2)transform.position + (Vector2.up * height);
        ShowTipping(carried, sway * SwayDegreesPerPixel);
        float groundRatio = _ride == null ? 1f : _ride.GroundRatio;
        ShowShadow(Mathf.Lerp(1f, CarriedShadowStrength, rise) * (1f - TipRatio) * groundRatio);
        _art.sortingOrder = BaseOrder;
    }

    // 구멍 쪽이 먼저 처지고, 처진 끝이 구멍 한가운데에 들어선 뒤 기운 방향을 따라 빠져 내려간다.
    private void ShowTipping(Vector2 carried, float swayDegrees)
    {
        float slide = SlideRatio;
        float tip = Mathf.SmoothStep(0f, 1f, TipRatio / SlideStartRatio);
        float degrees = swayDegrees + Mathf.Lerp(TipDegrees * tip, SlideDegrees, slide);
        float scale = Mathf.Lerp(1f, Mathf.Min(1f, _hole.OpeningWidth / _width), slide);
        float length = _loot.RemainingSize.x * scale;
        Vector2 axis = Quaternion.Euler(0f, 0f, SlideDegrees) * Vector2.right;
        float enter = Mathf.SmoothStep(0f, 1f, slide / EnterRatio);
        float sink = Mathf.Clamp01((slide - EnterRatio) / (1f - EnterRatio));
        Vector2 entry = _hole.EntryPoint + (axis * (length * EntryLengthRatio));
        Vector2 sunk = _hole.FindSunkPoint(_loot.RemainingSize.y * scale) - (axis * (length * 0.5f));
        var position = Vector2.Lerp(Vector2.Lerp(carried, entry, enter), sunk, sink * sink);
        _body.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, degrees));
        _body.localScale = new Vector3(scale, scale, 1f);
        ApplyShade(slide * slide);

        if (slide > 0f)
        {
            _art.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        if (TipRatio > 0f && SideLoot.GetHome(Kind) >= LootKind.Watermelon)
        {
            _hole.Widen();
        }
    }

    private void ShowShadow(float strength)
    {
        Color color = _shadowColor;
        color.a *= strength;
        _shadow.color = color;
    }

    private void ApplyShade(float shade)
    {
        _art.GetPropertyBlock(_properties);
        _properties.SetFloat(s_shadeId, shade);
        _art.SetPropertyBlock(_properties);
    }
}
