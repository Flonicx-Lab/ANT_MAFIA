using UnityEngine;

// 동전 하나가 받침에서 솟아 바닥에 눕고 주워져 사라지는 모습을 그 값과 함께 맡는다.
public class CoinView : MonoBehaviour
{
    private const float RiseSeconds = 0.22f;
    private const float AirSeconds = 0.38f;
    private const float BounceSeconds = 0.18f;
    private const float LeaveSeconds = 0.15f;
    private const float ArcHeight = 1f;
    private const float BounceHeight = 0.16f;
    private const float BounceTilt = 14f;
    private const float LeaveHop = 0.3f;
    private const float LeaveSize = 0.6f;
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

    private Transform _hole;
    private Color _shadowColor;
    private Vector2 _from;
    private Vector2 _leaveTarget;
    private float _age;

    public float ViewRatio { private get; set; } = 1f;
    public CoinState State { get; private set; }
    public decimal Amount { get; private set; }

    // 떠 있는 동안에도 누울 자리를 가리킨다.
    public Vector2 Landing { get; private set; }

    private void Awake()
    {
        _shadowColor = _shadow.color;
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

    public void Spread(Vector2 center, float factor)
    {
        Landing = center + ((Landing - center) * factor);
    }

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
        _art.sortingOrder = LeavingOrder;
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
                ShowLeaving(Mathf.Clamp01(_age / LeaveSeconds));
                break;
        }
    }

    private void ResetTo(decimal amount, Vector2 landing, CoinState state)
    {
        gameObject.SetActive(true);
        Amount = amount;
        Landing = landing;
        State = state;
        _age = state == CoinState.Lying ? BounceSeconds : 0f;
        _art.color = Color.white;
        transform.position = landing;
    }

    // 통로에서는 통로 마스크가, 구멍에서는 구멍 마스크가 동전을 자른다.
    private void ShowRising(float progress)
    {
        Vector2 hole = _hole.position;
        var position = Vector2.Lerp(_from, hole + new Vector2(0f, HoleTopY * ViewRatio), progress);
        bool isInHole = position.y > hole.y + (InsideHoleY * ViewRatio);
        _art.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        _art.sortingOrder = isInHole ? InsideHoleOrder : PassageOrder;
        ShowSpinning(position);
        ShowShadow(0f);
    }

    private void ShowInAir(float progress)
    {
        Vector2 start = (Vector2)_hole.position + new Vector2(0f, HoleTopY * ViewRatio);
        var ground = Vector2.Lerp(start, Landing, progress);
        transform.position = ground;
        _art.maskInteraction = SpriteMaskInteraction.None;
        _art.sortingOrder = FlyingOrder;
        ShowSpinning(ground + new Vector2(0f, ArcHeight * ViewRatio * 4f * progress * (1f - progress)));

        // 구멍 위에는 그림자가 질 바닥이 없다.
        ShowShadow(Mathf.Clamp01((progress - 0.6f) / 0.4f));
    }

    private void ShowBounce()
    {
        float progress = Mathf.Clamp01(_age / BounceSeconds);
        float lift = Mathf.Sin(progress * Mathf.PI);
        ShowOnGround(BounceHeight * lift, BounceTilt * lift);
    }

    private void ShowOnGround(float height, float tilt)
    {
        transform.position = Landing;
        _art.sprite = _flatArt;
        _art.maskInteraction = SpriteMaskInteraction.None;
        _art.sortingOrder = LyingOrder - Mathf.RoundToInt(Landing.y * LyingOrderPerUnit);
        _art.transform.localPosition = new Vector3(0f, height, 0f);
        _art.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        _art.transform.localScale = Vector3.one * CalculateScale();
        ShowShadow(1f);
    }

    private void ShowSpinning(Vector2 position)
    {
        ShowFace(position, new Vector2(Mathf.Max(ThinnestSpin, Mathf.Abs(Mathf.Cos(_age * SpinSpeed))), 1f));
    }

    private void ShowFace(Vector2 position, Vector2 size)
    {
        _art.sprite = _faceArt;
        _art.transform.position = position;
        _art.transform.localRotation = Quaternion.identity;
        _art.transform.localScale = size * CalculateScale();
    }

    private void ShowLeaving(float progress)
    {
        var position = Vector2.Lerp(Landing, _leaveTarget, progress);
        position.y += LeaveHop * ViewRatio * Mathf.Sin(progress * Mathf.PI);

        // 한꺼번에 주운 동전은 박자가 같아 돌리면 모두 함께 얇아진다.
        ShowFace(position, Vector2.one * Mathf.Lerp(1f, LeaveSize, progress));
        _art.color = new Color(1f, 1f, 1f, 1f - (progress * progress));
        ShowShadow(1f - progress);
        State = progress < 1f ? CoinState.Leaving : CoinState.Idle;
    }

    private void ShowShadow(float strength)
    {
        Color color = _shadowColor;
        color.a *= strength;
        _shadow.color = color;
    }

    private float CalculateScale() => _width / _art.sprite.bounds.size.x;
}
