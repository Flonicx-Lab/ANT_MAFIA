using System.Collections;
using UnityEngine;

// 구역의 주인 벌레 한 마리다. 길목을 지키며 가리키거나 볼일이 생기면 밝아지고, 돈을 받고 떠나거나 싸운다.
public class OwnerView : MonoBehaviour
{
    private const float BreathSeconds = 2.6f;
    private const float BreathRatio = 0.03f;
    private const float PaySeconds = 0.55f;
    private const float PayHeight = 1.6f;
    private const float NodSeconds = 0.35f;
    private const float NodRatio = 0.14f;
    private const float StaggerSeconds = 0.3f; // 돈다발의 무게에 휘청하는 시간이다
    private const float StaggerDegrees = 9f;
    private const float StaggerDrop = 0.12f;
    private const float NodDegrees = 7f;
    private const float LeapHeightRatio = 0.42f; // 먼지 위로 상체가 드러나는 높이다
    private const float LeapDegrees = 16f;
    private const float FarewellSeconds = 0.6f; // 떠나는 말을 읽을 틈이다
    private const float LeaveSeconds = 1.1f;
    private const float BegSeconds = 1.4f;
    private const float FleeSeconds = 0.6f;
    private const float HopHeight = 0.22f;
    private const int HopCount = 5;
    private const float ShakeDistance = 0.09f;
    private const float ShakeSpeed = 46f;
    private const float ScaredDistance = 0.022f; // 말풍선을 읽는 데 거슬리지 않게 잘게 떤다
    private const float PointSeconds = 0.08f; // 가리키면 0.1초 안에 답한다
    private const float RaiseDegrees = 6f;
    private const float RaiseRatio = 0.06f;
    private const float BeckonSeconds = 2.4f; // 깜빡이지 않고 숨 쉬듯 밝아졌다 가라앉는 시간이다
    private const float BeckonMinStrength = 0.25f;
    private const float BeckonMaxStrength = 0.8f;
    private const float GlowRatio = 0.16f; // 키에 곱한, 테두리와 번지는 빛을 합친 폭이다. 멀리서 보는 큰 주인도 화면에서 같은 굵기다
    private const float FlinchSeconds = 0.5f;
    private const float FlinchHeight = 0.14f;
    private const float FlinchDegrees = 7f;
    private const float GloatSeconds = 1.8f;
    private const float GloatRatio = 0.1f;
    private const float GloatDegrees = 8f;
    private const int LaughCount = 5;
    private const float ReachRatio = 0.9f; // 그림 둘레의 빈 곳은 누르는 자리에서 뺀다
    private const float OrderPerUnit = 100f; // 장물과 개미처럼 발이 낮을수록 앞에 그린다
    private const int FrontOrder = 1700; // 치우는 물건보다 앞이다

    private static readonly int s_strengthId = Shader.PropertyToID("_Strength");
    private static readonly int s_reachId = Shader.PropertyToID("_Reach");

    [SerializeField] private SpriteRenderer _art; // 원점은 발바닥이다
    [SerializeField] private SpriteRenderer _glow; // 그림의 자식이고 같은 그림을 쓴다
    [SerializeField] private bool _isArtFacingRight; // 그림이 오른쪽을 보면 켠다. 서 있을 때는 늘 왼쪽을 본다
    [SerializeField] private Vector2 _cryRatio; // 서 있는 그림의 왼쪽 아래에서 잰, 말풍선의 꼬리 끝이 올 자리다
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private SoundCue _fleeCue;
    [SerializeField] private SpriteRenderer _payment; // 받은 돈다발이다. 받기 전에는 숨긴다

    private Vector3 _home;
    private Vector3 _artHome;
    private Vector3 _artScale;
    private Vector3 _paymentHome;
    private MaterialPropertyBlock _properties;
    private Vector2 _cryPoint;
    private float _pointedRatio;
    private float _flinchAge = FlinchSeconds;
    private bool _isBusy;

    public Vector2 Position => transform.position;

    public float Height => _art.bounds.size.y;

    public float Width => _art.bounds.size.x;

    // 숨 쉬거나 떨어도 바뀌지 않는, 서 있을 때의 크기다.
    public Vector2 StandingSize { get; private set; }

    // 마우스가 올라와 있다.
    public bool IsPointed { private get; set; }

    // 아직 만나지 않았거나 지금 구역을 넘겨받을 수 있어, 눌러 보라고 스스로 밝아진다.
    public bool IsBeckoning { private get; set; }

    // 앞에 칼이 꽂혀 있어 떤다.
    public bool IsScared { private get; set; }

    // 서 있을 때의 자리다. 숨 쉬고 비틀거려도 말풍선은 흔들리지 않는다.
    public Vector2 CryPoint => _cryPoint;

    // 숨 쉬거나 웃어도 흔들리지 않는, 서 있을 때의 머리 위 끝이다.
    public Vector2 HeadPoint { get; private set; }

    // 등을 돌린 뒤에는 빈자리에 말풍선이 남지 않게 한다.
    public bool HasLeft { get; private set; }

    private void Awake()
    {
        _home = transform.position;
        _artHome = _art.transform.localPosition;
        _artScale = _art.transform.localScale;
        _paymentHome = _payment.transform.localPosition;
        _properties = new MaterialPropertyBlock();
    }

    private void Update()
    {
        float goal = IsPointed && !_isBusy ? 1f : 0f;
        _pointedRatio = Mathf.MoveTowards(_pointedRatio, goal, Time.unscaledDeltaTime / PointSeconds);
        ShowGlow();

        if (!_isBusy)
        {
            Stand();
        }
    }

    // 그림의 크기에서 재므로 주인의 자리와 크기가 바뀌어도 따라간다.
    public bool Contains(Vector2 point)
    {
        Bounds bounds = _art.bounds;
        Vector2 gap = point - (Vector2)bounds.center;

        return Mathf.Abs(gap.x) <= bounds.extents.x * ReachRatio && Mathf.Abs(gap.y) <= bounds.extents.y * ReachRatio;
    }

    // area는 땅에 놓일 것이 차지하는 자리다.
    public bool Overlaps(Rect area)
    {
        Bounds bounds = _art.bounds;
        Vector2 size = bounds.size * ReachRatio;

        return new Rect((Vector2)bounds.center - (size * 0.5f), size).Overlaps(area);
    }

    // 상납금이 모이거나 이길 힘이 된 순간 한 번 움찔한다.
    public void Flinch() => _flinchAge = 0f;

    public void Show(bool isShown)
    {
        gameObject.SetActive(isShown);

        if (!isShown)
        {
            return;
        }

        transform.position = _home;
        IsScared = false;
        HasLeft = false;
        Rest();
        _art.flipX = _isArtFacingRight;
        _art.transform.localScale = _artScale;
        _cryPoint = (Vector2)_art.bounds.min + Vector2.Scale(_art.bounds.size, _cryRatio);
        StandingSize = _art.bounds.size;
        HeadPoint = new Vector2(_home.x, _art.bounds.max.y);
        _payment.enabled = false;
        SetOrder(-Mathf.RoundToInt(_home.y * OrderPerUnit));
    }

    // 구멍에서 던진 돈다발을 받아 들고 걸어 나간다.
    public IEnumerator TakeMoneyRoutine(Vector2 from, float exitX, float speechSeconds)
    {
        _isBusy = true;
        SetOrder(FrontOrder);
        Squash(0f);
        _payment.enabled = true;
        SoundPlayer.Instance.PlayTribute();
        Vector2 hand = transform.TransformPoint(_paymentHome);

        for (float elapsed = 0f; elapsed < PaySeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / PaySeconds;
            Vector2 arc = Vector2.up * (Mathf.Sin(progress * Mathf.PI) * PayHeight);
            _payment.transform.position = Vector2.Lerp(from, hand, progress) + arc;
            yield return null;
        }

        _payment.transform.localPosition = _paymentHome;

        // 묵직한 돈다발에 손이 처지고 몸이 쏠렸다 돌아온다.
        for (float elapsed = 0f; elapsed < StaggerSeconds; elapsed += Time.deltaTime)
        {
            float weight = Mathf.Sin(elapsed / StaggerSeconds * Mathf.PI);
            _payment.transform.localPosition = _paymentHome + (Vector3.down * (StaggerDrop * weight));
            Lean(StaggerDegrees * weight);
            yield return null;
        }

        _payment.transform.localPosition = _paymentHome;

        for (float elapsed = 0f; elapsed < NodSeconds; elapsed += Time.deltaTime)
        {
            float nod = Mathf.Sin(elapsed / NodSeconds * Mathf.PI);
            Squash(-NodRatio * nod);
            Lean(NodDegrees * nod);
            yield return null;
        }

        Lean(0f);
        yield return new WaitForSeconds(FarewellSeconds + speechSeconds);
        yield return LeaveRoutine(exitX, LeaveSeconds);
    }

    // 먼지 속에서 맞는 동안 부른다. leap은 먼지 위로 튀어나온 정도이고 부호는 기우는 쪽이다.
    public void Shake(float leap)
    {
        _isBusy = true;
        float height = Height * LeapHeightRatio * Mathf.Abs(leap) / transform.lossyScale.y;
        _art.transform.localPosition = _artHome
            + new Vector3(Mathf.Sin(Time.time * ShakeSpeed) * ShakeDistance, height, 0f);
        Lean(LeapDegrees * leap);
    }

    // 이긴 주인이 가슴을 부풀리고 웃어 젖힌다.
    public IEnumerator GloatRoutine()
    {
        _isBusy = true;
        _art.transform.localPosition = _artHome;

        for (float elapsed = 0f; elapsed < GloatSeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / GloatSeconds;
            float pride = Mathf.Sin(progress * Mathf.PI);
            float laugh = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * LaughCount));
            Squash(GloatRatio * pride * (1f + laugh));
            Lean(-GloatDegrees * pride);
            yield return null;
        }

        Rest();
    }

    // 진 주인은 한마디 할 동안 떨다가 달아난다.
    public IEnumerator FleeRoutine(float exitX, float speechSeconds)
    {
        _isBusy = true;
        SetOrder(FrontOrder);
        Lean(0f);

        for (float elapsed = 0f; elapsed < BegSeconds + speechSeconds; elapsed += Time.deltaTime)
        {
            Shake(0f);
            yield return null;
        }

        _art.transform.localPosition = _artHome;
        SoundPlayer.Instance.Play(_fleeCue);

        yield return LeaveRoutine(exitX, FleeSeconds);
    }

    // 서 있던 쪽과 반대인 오른쪽으로 뛴다.
    private IEnumerator LeaveRoutine(float exitX, float seconds)
    {
        HasLeft = true;
        _art.flipX = !_isArtFacingRight;
        Vector3 start = transform.position;

        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / seconds;
            float hop = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * HopCount));
            transform.position = new Vector3(Mathf.Lerp(start.x, exitX, progress * progress), start.y, start.z);
            _art.transform.localPosition = _artHome + (Vector3.up * (hop * HopHeight));
            Squash((hop - 0.5f) * NodRatio);
            yield return null;
        }

        gameObject.SetActive(false);
    }

    private void Rest()
    {
        _isBusy = false;
        _art.transform.localPosition = _artHome;
        Lean(0f);
    }

    // 왼쪽을 보고 서므로 시계 방향으로 돌리면 고개가 들린다.
    private void Stand()
    {
        _flinchAge = Mathf.Min(FlinchSeconds, _flinchAge + Time.deltaTime);
        float flinch = Mathf.Sin(_flinchAge / FlinchSeconds * Mathf.PI);
        float shiver = Mathf.Sin(_flinchAge * ShakeSpeed) * flinch;
        float breath = Mathf.Sin(Time.time * Mathf.PI * 2f / BreathSeconds);
        float tremble = IsScared ? Mathf.Sin(Time.time * ShakeSpeed) * ScaredDistance : 0f;
        _art.transform.localPosition = _artHome + new Vector3(tremble, FlinchHeight * flinch, 0f);
        Squash((BreathRatio * breath) + (RaiseRatio * _pointedRatio));
        Lean((FlinchDegrees * shiver) - (RaiseDegrees * _pointedRatio));
    }

    private void ShowGlow()
    {
        float strength = Mathf.Max(_pointedRatio, FindBeckonStrength());
        _glow.enabled = strength > 0f;

        if (!_glow.enabled)
        {
            return;
        }

        Vector2 size = _glow.sprite.bounds.size;
        float width = Height * GlowRatio / _glow.transform.lossyScale.y;
        _glow.GetPropertyBlock(_properties);
        _properties.SetFloat(s_strengthId, strength);
        _properties.SetVector(s_reachId, new Vector4(width / size.x, width / size.y, size.x, size.y));
        _glow.SetPropertyBlock(_properties);
    }

    private float FindBeckonStrength()
    {
        if (!IsBeckoning || _isBusy)
        {
            return 0f;
        }

        float breath = (Mathf.Sin(Time.time * Mathf.PI * 2f / BeckonSeconds) + 1f) * 0.5f;

        return Mathf.Lerp(BeckonMinStrength, BeckonMaxStrength, breath);
    }

    private void SetOrder(int order)
    {
        _shadow.sortingOrder = order - 2;
        _glow.sortingOrder = order - 1;
        _art.sortingOrder = order;
        _payment.sortingOrder = order + 1;
    }

    private void Lean(float degrees) => _art.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);

    // 원점이 발바닥이라 눌려도 바닥에서 뜨지 않는다.
    private void Squash(float ratio)
    {
        _art.transform.localScale = Vector3.Scale(_artScale, new Vector3(1f - (ratio * 0.5f), 1f + ratio, 1f));
    }
}
