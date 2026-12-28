using System.Collections.Generic;
using UnityEngine;

// 통로로 굴러떨어진 조각과 통째로 든 장물을 받침에 닿는 순간 동전과 돈다발로 바꾼다. 그 충격에 받침이 눌리고 상인이 고개를 끄덕인다.
public class PassageView : MonoBehaviour
{
    private const float FallSeconds = 0.25f;
    private const float RollDegrees = -400f;
    private const float SwayDistance = 0.05f;
    private const float PressSeconds = 0.07f;
    private const float ReleaseSeconds = 0.22f;
    private const float SquashRatio = 0.16f;
    private const float NodDegrees = 11f;
    private const float NodDrop = 0.05f;
    private const float ThumpStrength = 1.7f; // 각설탕을 통째로 떨어뜨렸을 때 조각보다 크게 누르는 정도다
    private const float DeepestNod = 2.4f; // 상인이 넘어져 보이지 않는 끝이다
    private const float GreetSeconds = 0.8f;
    private const float GreetDegrees = 30f;
    private const float GreetHoldRatio = 0.3f;
    private const float DustSeconds = 0.4f;
    private const float DustStartSize = 0.45f;
    private const float DustSize = 0.75f; // 눌리는 상자를 가리지 않는 크기다
    // 원래 장물의 LootKind 순서다. 드문 장물일수록 크게 떨어진다.
    private static readonly float[] s_weightRatios = { 1f, 1.15f, 1.35f, 1.6f, 2f };
    // 통로의 위 끝에서 잰 자리다. 시작은 마스크에 가려진 곳이다.
    private static readonly Vector2 s_topOffset = new(0f, 0.25f);
    private static readonly Vector2 s_bottomOffset = new(0f, -2f);

    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private float _pieceScale = 0.055f;
    [SerializeField] private int _pieceOrder = -1865; // 받침보다 앞이고 통로 마스크가 자르는 순서다
    [SerializeField] private Transform _receiver;
    [SerializeField] private float _receiverHalfHeight = 0.42f; // 눌려도 밑면이 바닥에 붙어 있게 한다
    [SerializeField] private Transform _merchant;
    [SerializeField] private SpriteRenderer _dust;

    private readonly List<Piece> _pieces = new();
    private readonly List<FallingLoot> _loots = new();
    private Vector3 _receiverPosition;
    private Vector3 _receiverScale;
    private Vector3 _merchantPosition;
    private Quaternion _merchantRotation;
    private float _pressRatio;
    private bool _isPressing;
    private float _pressStrength;
    private Vector3 _dustScale;
    private float _dustAge = DustSeconds;
    private float _dustRatio = 1f;
    private float _greetAge = GreetSeconds;
    private bool _isLuckTaken;

    private struct Piece
    {
        public SpriteRenderer Renderer;
        public decimal Amount;
        public BiteLuck Luck;
        public float Age;
    }

    private struct FallingLoot
    {
        public LootLiftView View;
        public decimal Amount;
        public float Age; // 달은 밟아 넣는 동안 0보다 작다
    }

    // 통째로 든 장물이 구멍 속으로 다 들어갔다. 값은 장물의 무게다.
    public event System.Action<float> LootSwallowed;

    // 개미들이 달을 밟은 순간이다. 값은 1부터 세는 횟수다.
    public event System.Action<int> MoonStomped;

    public decimal FallingAmount
    {
        get
        {
            decimal amount = 0m;

            foreach (Piece piece in _pieces)
            {
                amount += piece.Amount;
            }

            foreach (FallingLoot loot in _loots)
            {
                amount += loot.Amount;
            }

            return amount;
        }
    }

    private void Awake()
    {
        _receiverPosition = _receiver.localPosition;
        _receiverScale = _receiver.localScale;
        _merchantPosition = _merchant.localPosition;
        _merchantRotation = _merchant.localRotation;
        _dustScale = _dust.transform.localScale;
        _dust.enabled = false;
    }

    private void Update()
    {
        for (int i = 0; i < _pieces.Count; i++)
        {
            AdvancePiece(i, Time.deltaTime);
        }

        for (int i = _loots.Count - 1; i >= 0; i--)
        {
            AdvanceLoot(i, Time.deltaTime);
        }

        AdvancePress(Time.deltaTime);
        AdvanceDust(Time.deltaTime);
    }

    // 그 종류의 장물이 아직 받침에 닿지 않았다.
    public bool IsDropping(LootKind kind) => _loots.Exists(loot => loot.View.Bite.Loot.Kind == kind);

    public bool TryTakeLuck()
    {
        bool isFree = !_isLuckTaken;
        _isLuckTaken = true;

        return isFree;
    }

    public void ReleaseLuck() => _isLuckTaken = false;

    public void Drop(decimal amount, Sprite art, BiteLuck luck)
    {
        int index = FindIdle();
        Piece piece = _pieces[index];
        piece.Amount = amount;
        piece.Luck = luck;
        piece.Renderer.transform.localScale = Vector3.one
            * (_pieceScale * (luck.HasFlag(BiteLuck.Big) ? AntCargo.BigSize : 1f));
        piece.Renderer.sprite = art;
        piece.Age = 0f;
        piece.Renderer.enabled = true;
        _pieces[index] = piece;
        AdvancePiece(index, 0f);
    }

    // 받은 장물은 받침에 닿을 때 여기서 치운다.
    public void DropLoot(LootLiftView view, decimal amount)
    {
        float age = view.Bite.Loot.Kind == LootKind.Moon ? -LootLiftView.TrampleSeconds : 0f;
        _loots.Add(new FallingLoot { View = view, Amount = amount, Age = age });

        if (age == 0f)
        {
            Swallow(view);
        }

        AdvanceLoot(_loots.Count - 1, 0f);
    }

    private void Swallow(LootLiftView view)
    {
        LootSwallowed?.Invoke(FindWeightRatio(view));
        view.Bite.LiftSound.BeginFall();
    }

    private static float FindWeightRatio(LootLiftView view) => s_weightRatios[(int)SideLoot.GetHome(view.Bite.Loot.Kind)];

    private int FindIdle()
    {
        for (int i = 0; i < _pieces.Count; i++)
        {
            if (!_pieces[i].Renderer.enabled)
            {
                return i;
            }
        }

        SpriteRenderer renderer = new GameObject("RollingPiece").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform);
        renderer.sortingOrder = _pieceOrder;
        renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        _pieces.Add(new Piece { Renderer = renderer });

        return _pieces.Count - 1;
    }

    private void AdvancePiece(int index, float deltaSeconds)
    {
        Piece piece = _pieces[index];

        if (!piece.Renderer.enabled)
        {
            return;
        }

        piece.Age += deltaSeconds;
        float progress = Mathf.Clamp01(piece.Age / FallSeconds);
        // 화면이 멀어지면 지하를 거꾸로 키우므로 통로 안의 자리도 통로의 크기를 따른다.
        var local = Vector2.Lerp(s_topOffset, s_bottomOffset, progress * progress);
        local.x += SwayDistance * Mathf.Sin(progress * Mathf.PI * 2f);
        Vector2 position = transform.TransformPoint(local);
        piece.Renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, RollDegrees * progress));

        if (progress >= 1f)
        {
            Pay(piece, position);
            piece.Amount = 0m;
            piece.Renderer.enabled = false;
            SoundPlayer.Instance.Play(SoundCue.Deliver);
            Press(1f);
        }

        _pieces[index] = piece;
    }

    // 금빛 조각에만 상인이 인사한다. 행운의 돈이 나왔으니 다음 개미가 행운을 보일 수 있다.
    private void Pay(Piece piece, Vector2 position)
    {
        _coins.Launch(piece.Amount, position, piece.Luck != BiteLuck.None);

        if (piece.Luck == BiteLuck.None)
        {
            return;
        }

        ReleaseLuck();
        _greetAge = piece.Luck.HasFlag(BiteLuck.Golden) ? 0f : _greetAge;
    }

    private void AdvanceLoot(int index, float deltaSeconds)
    {
        FallingLoot loot = _loots[index];
        bool isTrampled = loot.Age < 0f;
        loot.Age += deltaSeconds;

        if (loot.Age < 0f)
        {
            Trample(loot.View, 1f + (loot.Age / LootLiftView.TrampleSeconds));
            _loots[index] = loot;
            return;
        }

        if (isTrampled)
        {
            Swallow(loot.View);
        }

        float progress = Mathf.Clamp01(loot.Age / FallSeconds);
        float passageRatio = transform.lossyScale.x;
        Vector2 landing = transform.TransformPoint(Vector2.Lerp(s_topOffset, s_bottomOffset, progress * progress));

        if (progress < 1f)
        {
            (float scale, float halfLength) = loot.View.FitInPassage(passageRatio);
            loot.View.ShowFalling(landing + (Vector2.up * halfLength), scale, _pieceOrder);
            _loots[index] = loot;
            return;
        }

        _loots.RemoveAt(index);
        loot.View.Bite.LiftSound.EndFall();
        Destroy(loot.View.gameObject);
        float weightRatio = FindWeightRatio(loot.View);
        _coins.LaunchBundle(loot.Amount, landing, weightRatio);
        Press(ThumpStrength * weightRatio);
        _dustRatio = weightRatio;
        _dustAge = 0f;
    }

    private void Trample(LootLiftView view, float ratio)
    {
        int landedCount = view.Stomp.LandedCount;
        view.Trample(ratio);

        if (view.Stomp.LandedCount > landedCount)
        {
            MoonStomped?.Invoke(view.Stomp.LandedCount);
        }
    }

    private void Press(float strength)
    {
        _pressStrength = _isPressing ? Mathf.Max(_pressStrength, strength) : strength;
        _isPressing = true;
    }

    private void AdvanceDust(float deltaSeconds)
    {
        _dustAge += deltaSeconds;
        float progress = Mathf.Clamp01(_dustAge / DustSeconds);
        _dust.enabled = progress < 1f;
        _dust.color = new Color(1f, 1f, 1f, 1f - (progress * progress));
        _dust.transform.localScale = _dustScale * (_dustRatio * DustSize) * Mathf.Lerp(DustStartSize, 1f, Mathf.Sqrt(progress));
    }

    // 조각이 몰려도 떨리지 않게 처음 자세로 돌아가지 않고 지금 눌린 데서 다시 누른다.
    private void AdvancePress(float deltaSeconds)
    {
        float goal = _isPressing ? 1f : 0f;
        _pressRatio = Mathf.MoveTowards(_pressRatio, goal, deltaSeconds / (_isPressing ? PressSeconds : ReleaseSeconds));
        _isPressing &= _pressRatio < 1f;

        float press = Mathf.SmoothStep(0f, 1f, _pressRatio) * _pressStrength;
        float squash = SquashRatio * press;
        _receiver.localPosition = _receiverPosition + (Vector3.down * (_receiverHalfHeight * squash));
        _receiver.localScale = Vector3.Scale(_receiverScale, new Vector3(1f + (squash * 0.4f), 1f - squash, 1f));
        float nod = Mathf.Min(press, DeepestNod);
        float degrees = Mathf.Max(NodDegrees * nod, GreetDegrees * CalculateGreeting(deltaSeconds));
        _merchant.localPosition = _merchantPosition + (Vector3.down * (NodDrop * nod));
        _merchant.localRotation = _merchantRotation * Quaternion.Euler(0f, 0f, degrees);
    }

    // 고개를 깊이 숙여 잠깐 머물렀다 든다.
    private float CalculateGreeting(float deltaSeconds)
    {
        _greetAge += deltaSeconds;
        float fold = (1f - GreetHoldRatio) * 0.5f;
        float progress = Mathf.Clamp01(_greetAge / GreetSeconds);

        return Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) / fold);
    }
}
