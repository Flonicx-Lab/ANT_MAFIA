using UnityEngine;

// 간부가 되는 개미가 제자리에서 빛나며 돌다가 모자를 쓰는 모습과, 간부의 커진 몸을 보여 준다.
[DefaultExecutionOrder(10)] // HeistScreen이 몸을 옮긴 뒤에 돌려야 도는 폭이 덮이지 않는다
public class AntCapoView : MonoBehaviour
{
    public const float HatSeconds = 0.7f; // SFX_Promote에서 「뿅」이 나는 때다

    private const float TurnCount = 3f;
    private const float TurnPower = 1.4f; // 1보다 커야 돌수록 빨라진다
    private const float ThinnestTurn = 0.3f; // 더 얇으면 종잇장처럼 보인다
    private const float PopSeconds = 0.22f;
    private const float PopRatio = 0.45f;
    private const float EndSeconds = 1.3f;
    private const float AdjustDegrees = 14f;
    private const float HonoredBodyRatio = 1.7f;
    private const int HonoredOrder = 1700; // 걷는 개미와 장물보다 앞이다
    private const float GlowSize = 1.35f;
    private const float FlashSize = 2.1f;

    [SerializeField] private SpriteRenderer _hat; // 머리의 자식이라 머리와 함께 움직인다
    [SerializeField] private SpriteRenderer[] _glows; // 몸 뒤와 몸 위에 하나씩 둔다
    [SerializeField] private float _size = 1.25f;

    private Vector3 _hatScale;
    private Quaternion _hatRotation;
    private Vector3[] _glowScales;
    private Color[] _glowColors;
    private float _side = 1f;
    private float _age = EndSeconds;

    // 화면에 모자를 쓴 간부다. 엔진보다 도는 만큼 늦다.
    public bool IsShown { get; private set; }

    public float SizeRatio { get; private set; } = 1f;

    // 도는 동안에는 제자리에 선다.
    public bool IsTurning => _age < HatSeconds;

    // 승진하는 동안 맨 앞에 보이고, 곁의 개미가 자리를 낸다.
    public int OrderBoost => IsPromoting ? HonoredOrder : 0;

    public float BodyRatio => IsPromoting ? HonoredBodyRatio : 1f;

    private bool IsPromoting => _age < EndSeconds;

    private void Awake()
    {
        _hatScale = _hat.transform.localScale;
        _hatRotation = _hat.transform.localRotation;
        _hat.enabled = false;
        _glowScales = System.Array.ConvertAll(_glows, glow => glow.transform.localScale);
        _glowColors = System.Array.ConvertAll(_glows, glow => glow.color);
        System.Array.ForEach(_glows, glow => glow.enabled = false);
    }

    // 소리는 게임의 빠르기나 카드와 상관없이 흐르고 멈춤 창에서만 멈춘다. 같은 시계로 돌아야 「뿅」에 맞는다.
    private void Update()
    {
        if (!IsPromoting || AudioListener.pause)
        {
            return;
        }

        _age += Time.unscaledDeltaTime;

        if (!IsTurning && !IsShown)
        {
            Show();
        }

        ApplyHat();
        ApplyGlow();
    }

    private void LateUpdate()
    {
        if (!IsTurning)
        {
            return;
        }

        float turned = Mathf.Pow(_age / HatSeconds, TurnPower) * TurnCount;
        float width = Mathf.Cos(turned * Mathf.PI * 2f);
        Vector3 size = transform.localScale;
        width = Mathf.Sign(width) * Mathf.Max(ThinnestTurn, Mathf.Abs(width));
        transform.localScale = new Vector3(_side * width * size.y, size.y, size.z);
    }

    // 이어 연 판의 간부는 처음부터 모자를 쓰고 있다.
    public void Restore()
    {
        Show();
        SizeRatio = _size;
    }

    // 소리를 트는 프레임이 도는 시작이다.
    public void Promote()
    {
        _side = Mathf.Sign(transform.localScale.x);
        _age = 0f;
        ApplyGlow();
        SoundPlayer.Instance.Play(SoundCue.Promote);
    }

    private void Show()
    {
        IsShown = true;
        _hat.enabled = true;
    }

    // 모자와 커진 몸이 함께 톡 튀어나왔다 제 크기로 돌아온다.
    private void ApplyHat()
    {
        if (!IsShown)
        {
            return;
        }

        float pop = Mathf.Sin(Mathf.Clamp01((_age - HatSeconds) / PopSeconds) * Mathf.PI) * PopRatio;
        SizeRatio = _size * (1f + (pop * 0.4f));
        _hat.transform.localScale = _hatScale * (1f + pop);
        // 얹힌 모자를 좌우로 한 번 고쳐 쓴다.
        float adjust = Mathf.InverseLerp(HatSeconds + PopSeconds, EndSeconds, _age);
        float degrees = AdjustDegrees * Mathf.Sin(adjust * Mathf.PI * 2f) * (1f - adjust);
        _hat.transform.localRotation = _hatRotation * Quaternion.Euler(0f, 0f, degrees);
    }

    // 도는 동안 점점 밝아지다 모자가 생기는 순간 번쩍 퍼지며 사라진다.
    private void ApplyGlow()
    {
        float charge = Mathf.Clamp01(_age / HatSeconds);
        float flash = Mathf.InverseLerp(HatSeconds, EndSeconds, _age);
        float size = IsTurning ? Mathf.Lerp(0.8f, GlowSize, charge) : Mathf.Lerp(FlashSize, GlowSize, flash);

        for (int i = 0; i < _glows.Length; i++)
        {
            Color color = _glowColors[i];
            color.a *= IsTurning ? Mathf.Lerp(0.35f, 1f, charge) : (1f - flash) * (1f - flash);
            _glows[i].color = color;
            _glows[i].transform.localScale = _glowScales[i] * size;
            _glows[i].enabled = IsPromoting;
        }
    }
}
