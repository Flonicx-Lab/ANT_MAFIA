using UnityEngine;

// 동전이나 돈다발 하나가 받침에서 솟아 바닥에 눕고 주워져 사라지는 모습을 그 값과 함께 맡는다.
public class CoinView : MonoBehaviour
{
    // 비질 두 번에 구멍까지 쓸려 가는 시간이다. 빗자루 소리의 동전이 나기 시작하는 때다.
    public const float StrokeSeconds = 0.55f;

    public const float WhirlSeconds = 0.6f;

    private const float FirstStrokeRatio = 0.51f; // 소리의 둘째 비질은 0.28초에 난다
    private const float RiseSeconds = 0.22f;
    private const float AirSeconds = 0.38f;
    private const float BounceSeconds = 0.18f;
    private const float LeaveSeconds = 0.15f;
    private const float WhirlTurns = 1.5f;
    private const float WhirlRadius = 0.55f;
    private const float WhirlLift = 1.1f;
    private const float WhirlFlatness = 0.4f; // 위에서 비스듬히 본 소용돌이다
    private const float ArcHeight = 1f;
    private const float BounceHeight = 0.16f;
    private const float BounceTilt = 14f;
    private const float FloatHeight = 0.06f; // 바닥에서 살짝 떠올랐다 가라앉는다
    private const float FloatSpeed = 2.6f;
    private const float FloatPhasePerUnit = 1.7f; // 이웃이 번갈아 떠오른다
    private const float TumbleSpeed = 1200f; // 동전이 아닌 돈은 두 바퀴 돌고 바로 눕는다
    private const float LeaveHop = 0.3f;
    private const float LuckyLabelRatio = 1.5f;
    private const float LeaveSize = 0.6f;
    private const float BundleRiseSize = 0.55f; // 통로의 두 기둥 사이로 올라올 크기다
    private const float SmallestBundle = 0.4f;
    private const int StandingOrderPerUnit = 100;
    private const float SpinSpeed = 24f;
    private const float ThinnestSpin = 0.2f;
    private const float HoleTopY = 0.1f;
    private const float InsideHoleY = -1.05f; // 통로 마스크와 구멍 마스크 사이의 안 보이는 높이다
    private const int PassageOrder = -1865;
    private const int InsideHoleOrder = -1005;
    private const int FlyingOrder = 600;
    private const int LyingOrder = -900; // 개미가 밟고 지나가게 개미보다 뒤에 둔다
    private const int LyingOrderPerUnit = 20;
    private const int LeavingOrder = 2000;

    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private Sprite _faceArt;
    [SerializeField] private Sprite _flatArt;
    [SerializeField] private float _width = 0.36f;
    [SerializeField] private Sprite[] _richArts; // 지폐, 돈다발, 금괴다. 자루는 비운다
    [SerializeField] private float[] _richAmounts = { 8f, 40f, 180f }; // 한 덩이가 이 값부터 그 그림이다
    [SerializeField] private float[] _richWidths = { 0.46f, 0.56f, 0.54f };
    [SerializeField] private float _pickDistance = 0.5f; // 1280x720에서 36px이다
    [SerializeField] private float _labelSize = 1f;
    [SerializeField] private bool _isBundle; // 돌지 않고 서 있으며, 수금개미가 주운 만큼 작아진다

    private Transform _hole;
    private Color _shadowColor;
    private Vector2 _from;
    private Vector2 _leaveTarget;
    private float _age;
    private decimal _wholeAmount;
    private int _look; // 0이면 동전이고, 1부터 _richArts의 순서다
    private Vector3 _shadowScale;
    private float _leaveSeconds;
    private bool _isStroked; // 비질에 끌려 바닥을 미끄러진다
    private bool _isWhirling; // 소용돌이에 말려 올라간다
    private bool _isSpilled; // 구멍이 아니라 땅에서 솟는다

    public bool IsBundle => _isBundle;
    public float PickDistance => _pickDistance;
    public float LabelSize => _labelSize * (IsLucky ? LuckyLabelRatio : 1f);

    // 행운으로 번 돈이라 주울 때 금액이 크게 뜬다.
    public bool IsLucky { private get; set; }

    // 회오리가 거둘 돈이다. 엔진의 바닥 돈에는 이미 없다.
    public bool IsWhirled { get; set; }

    // 돈다발의 크기다. 각설탕의 돈다발이 1이다.
    public float SizeRatio { private get; set; } = 1f;
    public float ViewRatio { private get; set; } = 1f;

    // 지금 구역에서 나올 수 있는 가장 좋은 돈이다. 0이면 동전만 나온다.
    public int RichestLook { private get; set; }
    public CoinState State { get; private set; }
    public decimal Amount { get; private set; }

    // 떠 있는 동안에도 누울 자리를 가리킨다.
    public Vector2 Landing { get; private set; }

    private void Awake()
    {
        _shadowColor = _shadow.color;
        _shadowScale = _shadow.transform.localScale;
    }

    public void Begin(Transform hole)
    {
        _hole = hole;
    }

    public void Launch(decimal amount, Vector2 from, Vector2 landing)
    {
        ResetTo(amount, landing, CoinState.Flying);
        _from = from;
        Advance(0f);
    }

    // 땅의 한 자리에서 솟는다. 기다리는 동안에는 보이지 않는다.
    public void Spill(decimal amount, Vector2 from, Vector2 landing, float delaySeconds)
    {
        ResetTo(amount, landing, CoinState.Flying);
        _isSpilled = true;
        _from = from;
        _age = RiseSeconds - delaySeconds;
        Advance(0f);
    }

    public void MoveTo(Vector2 landing) => Landing = landing;

    public void Lay(decimal amount, Vector2 landing)
    {
        ResetTo(amount, landing, CoinState.Lying);
        ShowOnGround(0f, 0f);
    }

    // 합쳐진 동전은 한 번 들썩여 돈이 더해진 것을 보인다.
    public void Absorb(decimal amount)
    {
        Amount += amount;
        _age = 0f;
        ChooseLook();
    }

    public void Reduce(decimal amount)
    {
        Amount -= amount;
    }

    public void Leave(Vector2 target)
    {
        State = CoinState.Leaving;
        _age = 0f;
        _leaveTarget = target;
        _leaveSeconds = LeaveSeconds;
        _isStroked = false;
        _isWhirling = false;
        _art.enabled = true;
        _art.sortingOrder = LeavingOrder;
    }

    public void LeaveByStroke(Vector2 target)
    {
        Leave(target);
        _leaveSeconds = StrokeSeconds;
        _isStroked = true;
    }

    public void LeaveByWhirl(Vector2 target)
    {
        Leave(target);
        _leaveSeconds = WhirlSeconds;
        _isWhirling = true;
    }

    // 한 번 쓸 때마다 빠르게 나갔다 느려진다. 시간과 움직인 거리 모두 0에서 1까지다.
    public static float CalculateStroke(float progress)
    {
        bool isFirst = progress < FirstStrokeRatio;
        float stroke = isFirst ? progress / FirstStrokeRatio : (progress - FirstStrokeRatio) / (1f - FirstStrokeRatio);
        float eased = 1f - ((1f - stroke) * (1f - stroke));

        return (isFirst ? eased : 1f + eased) * 0.5f;
    }

    public void Hide()
    {
        State = CoinState.Idle;
        Amount = 0m;
        gameObject.SetActive(false);
    }

    public void Advance(float deltaSeconds)
    {
        _age += deltaSeconds;

        switch (State)
        {
            case CoinState.Flying when _age < RiseSeconds && _isSpilled:
                _art.enabled = false;
                ShowShadow(0f);
                break;
            case CoinState.Flying when _age < RiseSeconds:
                ShowRising(_age / RiseSeconds);
                break;
            case CoinState.Flying when _age < RiseSeconds + AirSeconds:
                ShowInAir((_age - RiseSeconds) / AirSeconds);
                break;
            case CoinState.Flying:
                State = CoinState.Bouncing;
                _age = 0f;
                ShowOnGround(0f, 0f);
                break;
            case CoinState.Bouncing:
                ShowBounce();
                State = _age < BounceSeconds ? CoinState.Bouncing : CoinState.Lying;
                break;
            case CoinState.Lying:
                ShowBounce();
                break;
            case CoinState.Leaving:
                ShowLeaving(Mathf.Clamp01(_age / _leaveSeconds));
                break;
        }
    }

    private void ResetTo(decimal amount, Vector2 landing, CoinState state)
    {
        gameObject.SetActive(true);
        Amount = amount;
        _wholeAmount = amount;
        Landing = landing;
        State = state;
        _age = state == CoinState.Lying ? BounceSeconds : 0f;
        _isSpilled = false;
        _look = 0;
        ChooseLook();
        _art.enabled = true;
        _art.color = Color.white;
        transform.position = landing;
    }

    // 합쳐지면 좋아지고, 수금개미가 덜어 가도 나빠지지 않는다.
    private void ChooseLook()
    {
        while (_look < Mathf.Min(RichestLook, _richArts.Length) && Amount >= (decimal)_richAmounts[_look])
        {
            _look++;
        }

        _shadow.transform.localScale = _shadowScale * (FindWidth() / _width);
    }

    private float FindWidth() => _look == 0 ? _width : _richWidths[_look - 1];

    private Sprite FindArt(Sprite coinArt) => _look == 0 ? coinArt : _richArts[_look - 1];

    // 통로에서는 통로 마스크가, 구멍에서는 구멍 마스크가 동전을 자른다.
    private void ShowRising(float progress)
    {
        Vector2 hole = _hole.position;
        var position = Vector2.Lerp(_from, hole + new Vector2(0f, HoleTopY * ViewRatio), progress);
        bool isInHole = position.y > hole.y + (InsideHoleY * ViewRatio);
        _art.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        _art.sortingOrder = isInHole ? InsideHoleOrder : PassageOrder;
        ShowSpinning(position, _isBundle ? BundleRiseSize / SizeRatio : 1f);
        ShowShadow(0f);
    }

    private void ShowInAir(float progress)
    {
        _art.enabled = true;
        Vector2 start = _isSpilled ? _from : (Vector2)_hole.position + new Vector2(0f, HoleTopY * ViewRatio);
        var ground = Vector2.Lerp(start, Landing, progress);
        transform.position = ground;
        _art.maskInteraction = SpriteMaskInteraction.None;
        _art.sortingOrder = FlyingOrder;
        Vector2 position = ground + new Vector2(0f, ArcHeight * ViewRatio * 4f * progress * (1f - progress));
        ShowSpinning(position, _isBundle ? Mathf.Lerp(BundleRiseSize / SizeRatio, 1f, progress * 2f) : 1f);

        // 구멍 위에는 그림자가 질 바닥이 없다.
        ShowShadow(Mathf.Clamp01((progress - 0.6f) / 0.4f));
    }

    private void ShowBounce()
    {
        float progress = Mathf.Clamp01(_age / BounceSeconds);
        float lift = Mathf.Sin(progress * Mathf.PI);
        float floating = (Mathf.Sin((Time.time * FloatSpeed) + (Landing.x * FloatPhasePerUnit)) + 1f) * 0.5f;
        float settled = Mathf.Clamp01((_age - BounceSeconds) / BounceSeconds);
        ShowOnGround((BounceHeight * lift) + (FloatHeight * floating * settled), BounceTilt * lift);
    }

    private void ShowOnGround(float height, float tilt)
    {
        transform.position = Landing;
        _art.sprite = FindArt(_flatArt);
        _art.maskInteraction = SpriteMaskInteraction.None;
        _art.sortingOrder = _isBundle
            ? -Mathf.RoundToInt(Landing.y * StandingOrderPerUnit)
            : LyingOrder - Mathf.RoundToInt(Landing.y * LyingOrderPerUnit);
        _art.transform.localPosition = new Vector3(0f, height, 0f);
        _art.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        _art.transform.localScale = Vector3.one * CalculateScale();
        ShowShadow(1f);
    }

    private void ShowSpinning(Vector2 position, float size)
    {
        bool isFlipping = !_isBundle && _look == 0;
        float width = !isFlipping ? 1f : Mathf.Max(ThinnestSpin, Mathf.Abs(Mathf.Cos(_age * SpinSpeed)));
        ShowFace(position, new Vector2(width, 1f) * size);

        if (_look > 0)
        {
            float leftSeconds = Mathf.Max(0f, RiseSeconds + AirSeconds - _age);
            _art.transform.localRotation = Quaternion.Euler(0f, 0f, leftSeconds * TumbleSpeed);
        }
    }

    private void ShowFace(Vector2 position, Vector2 size)
    {
        _art.sprite = FindArt(_faceArt);
        _art.transform.position = position;
        _art.transform.localRotation = Quaternion.identity;
        _art.transform.localScale = size * CalculateScale();
    }

    private void ShowLeaving(float progress)
    {
        if (_isWhirling)
        {
            ShowWhirling(progress);
            return;
        }

        var position = Vector2.Lerp(Landing, _leaveTarget, _isStroked ? CalculateStroke(progress) : progress);
        position.y += _isStroked ? 0f : LeaveHop * ViewRatio * Mathf.Sin(progress * Mathf.PI);
        // 비질에 끌린 돈은 구멍에 닿을 때까지 보인다.
        float fading = _isStroked ? Mathf.Clamp01((progress - 0.9f) / 0.1f) : progress;

        // 한꺼번에 주운 동전은 박자가 같아 돌리면 모두 함께 얇아진다.
        ShowFace(position, Vector2.one * Mathf.Lerp(1f, LeaveSize, progress));
        _art.color = new Color(1f, 1f, 1f, 1f - (fading * fading));
        ShowShadow(1f - fading);
        State = progress < 1f ? CoinState.Leaving : CoinState.Idle;
    }

    // 제자리에서 말려 올라 구멍 위로 돌며 빨려 든다.
    private void ShowWhirling(float progress)
    {
        float swell = Mathf.Sin(progress * Mathf.PI);
        float angle = progress * WhirlTurns * Mathf.PI * 2f;
        Vector2 spin = new(Mathf.Sin(angle), (1f - Mathf.Cos(angle)) * WhirlFlatness);
        var position = Vector2.Lerp(Landing, _leaveTarget, progress * progress);
        position += ((spin * WhirlRadius) + (Vector2.up * WhirlLift)) * (swell * ViewRatio);
        ShowFace(position, Vector2.one * Mathf.Lerp(1f, LeaveSize, progress));
        _art.color = Color.white;
        ShowShadow(1f - progress);
        State = progress < 1f ? CoinState.Leaving : CoinState.Idle;
    }

    private void ShowShadow(float strength)
    {
        Color color = _shadowColor;
        color.a *= strength;
        _shadow.color = color;
    }

    private float CalculateScale() => FindWidth() * SizeRatio * CalculateBundleRatio() / _art.sprite.bounds.size.x;

    // 다 주워진 돈다발은 남은 값이 0이라 마지막 크기로 사라진다.
    private float CalculateBundleRatio()
    {
        return _isBundle && _wholeAmount > 0m
            ? Mathf.Lerp(SmallestBundle, 1f, Mathf.Sqrt((float)(Amount / _wholeAmount)))
            : 1f;
    }
}
