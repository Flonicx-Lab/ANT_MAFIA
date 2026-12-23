using System.Collections.Generic;
using UnityEngine;

// 구멍 하나의 크기와 둘레의 길, 놓는 자리, 구멍 속으로 떨어져 통로로 넘어가는 조각을 맡는다.
public class HoleView : MonoBehaviour
{
    public const int SinkingOrder = 590; // 구멍 위쪽만 남기는 마스크가 자르는 순서다

    private const int AroundStepDegrees = 20;
    private const float NearDistance = 3f;
    private const float AroundGap = 0.25f; // 테두리를 도는 개미의 발과 테두리 사이다
    private const float AroundHoneyPotGap = 1f; // 꿀단지개미가 서 있으면 그 바깥으로 돈다
    private const float EnterSeconds = 0.12f;
    private const float FarthestEnterSeconds = 0.32f;
    private const float ThrowSpeed = 8f;
    private const float ThrowHeightRatio = 0.3f; // 던지는 거리에 대한 포물선 높이다
    private const float TumbleSpeed = 300f;
    private const float SinkSeconds = 0.15f;
    private const int FallingOrder = 600;
    private const float WidenRatio = 0.3f;
    private const float WidenSeconds = 0.2f;
    private const float StepOffSpeed = 4f;
    private const float RimGap = 1.5f;
    private const float BaseOpeningWidth = 1.9f;
    private const float FrontRimDepth = 0.5f;
    private const int BackDropBlockCount = 4; // 꿀단지개미가 이만큼 서면 구멍 뒤쪽에서 놓을 자리가 없다
    // 아래는 모두 구멍 가운데에서 잰 자리다.
    private static readonly Vector2 s_headOffset = new(1.25f, -0.125f);
    private static readonly Vector2 s_headBesideSlide = new(1.3f, 0.3f); // 미끄럼틀 끝이 오른쪽 아래에 닿는다
    private static readonly Vector2 s_rimRadius = new(1.15f, 0.55f);
    private static readonly Vector2 s_backDropOffset = new(0.85f, 0.5f);
    private static readonly Vector2 s_enterOffset = new(0.42f, -0.04f);
    private static readonly Vector2 s_sinkOffset = new(0.3f, -0.5f);
    private static readonly Vector2 s_emergeOffset = new(1.05f, 0.35f); // 뛰어나와 내려서는 테두리 바깥이다
    private static readonly Vector2 s_honeyPotGap = new(0.4f, 0.25f); // 테두리부터 꿀단지개미의 발까지다
    // 산 순서대로 서는 각도다. 줄의 첫자리와 서로를 덮지 않는 값이다.
    private static readonly int[] s_honeyPotDegrees = { 151, 107, 188, 73, 29 };

    [SerializeField] private PassageView _passage;
    [SerializeField] private float _pieceScale = 0.044f;
    [SerializeField] private int _insideOrder = -1005; // 어두운 속보다 앞, 테두리보다 뒤다
    [SerializeField] private Transform[] _openingParts; // 큰 장물이 들어갈 때 함께 벌어진다

    private readonly List<Piece> _pieces = new();
    private readonly HeistAntView[] _droppers = new HeistAntView[2]; // 줄 맨 앞, 구멍 뒤쪽 순서다
    private int _emergeCount;
    private Vector3[] _openingScales;
    private float _widenRatio;
    private bool _isWidening;
    private HolePlaces _places;
    private float _sizeRatio = 1f;
    private int _honeyPotCount;
    private SlideView _slide;

    private struct Piece
    {
        public SpriteRenderer Renderer;
        public Vector2 From;
        public decimal Amount;
        public Sprite Art;
        public BiteLuck Luck;
        public float Age;
        public float EnterSeconds;
    }

    // 놓는 자리에서 놓는 개미가 비켰다.
    public bool IsHeadFree => _droppers[0] == null;

    // 모인 개미가 서는 자리다. 화면이 켜지기 전에도 장물 자리를 받는다.
    public HolePlaces Places => _places ??= new HolePlaces(this);

    // 놓는 자리다. 구멍이 커지면 그만큼 함께 밀린다.
    public Vector2 HeadPoint => Center + ((_slide == null ? s_headOffset : s_headBesideSlide) * _sizeRatio);

    // 이 구멍 속으로 떨어지는 중인 돈이다. 통로는 두 구멍이 함께 써서 넣지 않는다.
    public decimal SinkingAmount
    {
        get
        {
            decimal amount = 0m;

            foreach (Piece piece in _pieces)
            {
                amount += piece.Amount;
            }

            return amount;
        }
    }

    // 통로에서 받침으로 떨어지는 중인 돈이다.
    public decimal FallingAmount => _passage.FallingAmount;

    // 땅에서 차지하는 자리다.
    public Rect Area => new(Center - (s_rimRadius * _sizeRatio), s_rimRadius * (_sizeRatio * 2f));

    public float OpeningWidth => BaseOpeningWidth * _sizeRatio;

    public Vector2 Center => transform.position;
    public float SizeRatio => _sizeRatio;

    // 가장자리가 눌려 납작해진 정도다. 음수면 위로 솟는다.
    public float Squash { private get; set; }

    private void Awake()
    {
        _openingScales = System.Array.ConvertAll(_openingParts, part => part.localScale);
    }

    private void Update()
    {
        AdvanceWidening(Time.deltaTime);

        for (int i = 0; i < _pieces.Count; i++)
        {
            AdvancePiece(i, Time.deltaTime);
        }
    }

    // 처음 크기에 대한 비율과 개미가 설 수 있는 범위다. 달라지면 모이는 자리를 다시 잡는다.
    public void Resize(float ratio, Rect standArea)
    {
        _sizeRatio = ratio;
        Places.Fit(standArea);
        transform.localScale = new Vector3(ratio, ratio, 1f);
    }

    public void MakeRoomFor(SlideView slide)
    {
        _slide = slide;
        Places.MakeRoomFor(slide);
    }

    // 기다리는 무리는 꿀단지개미의 바깥에 선다.
    public void ReserveHoneyPots(int count)
    {
        _honeyPotCount = count;
        Places.ReserveHoneyPots(count);
    }

    // 구멍 테두리에 가장 가까이 붙은 자리다.
    public Vector2 FindHoneyPotPoint(int index)
    {
        float angle = s_honeyPotDegrees[index] * Mathf.Deg2Rad;
        Vector2 radius = (s_rimRadius * _sizeRatio) + s_honeyPotGap;

        return Center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
    }

    // 잇달아 나오는 개미가 포개지지 않게 좌우로 번갈아 나온다.
    public Vector2 PickEmergePoint()
    {
        float side = _emergeCount++ % 2 == 0 ? 1f : -1f;

        return Center + (new Vector2(s_emergeOffset.x * side, s_emergeOffset.y) * _sizeRatio);
    }

    // 모인 개미는 구멍을 바라본다.
    public float FindQueueFacing(Vector2 point) => point.x > Center.x ? -1f : 1f;

    // 곧장 가면 구멍 위를 지나는 길은 테두리를 따라 구멍 뒤쪽으로 돌아간다. 도는 도중에 다시 불러도 되돌아가지 않는다.
    public void AddAround(List<Vector2> path, Vector2 from, Vector2 goal)
    {
        float gap = _honeyPotCount > 0 ? AroundHoneyPotGap : AroundGap;
        Vector2 radius = (s_rimRadius * _sizeRatio) + new Vector2(gap, gap);
        float degrees = FindDegrees(from, radius);
        float goalDegrees = FindDegrees(goal, radius);

        while (IsOverHole(from, goal) && !Mathf.Approximately(degrees, goalDegrees))
        {
            degrees = Mathf.MoveTowards(degrees, goalDegrees, AroundStepDegrees);
            from = FindEllipsePoint(degrees, radius);
            path.Add(from);
        }
    }

    // 큰 장물이 들어가며 벌어진 구멍 위에 서 있던 개미가 테두리 밖으로 물러설 자리다.
    public Vector2 StepOff(Vector2 point, float deltaSeconds)
    {
        return Vector2.MoveTowards(point, FindOutside(point, 0f), StepOffSpeed * deltaSeconds);
    }

    // 지금 벌어진 구멍의 테두리에서 gap만큼 밖으로 밀어낸 자리다. 이미 밖이면 그대로다.
    public Vector2 FindOutside(Vector2 point, float gap)
    {
        Vector2 radius = s_rimRadius * (_sizeRatio * (1f + (WidenRatio * _widenRatio))) + (Vector2.one * gap);
        Vector2 offset = (point - Center) / radius;

        return offset.sqrMagnitude is 0f or >= 1f ? point : Center + (offset.normalized * radius);
    }

    public bool IsNear(Vector2 point) => Vector2.Distance(point, Center) < NearDistance * _sizeRatio;

    // 거의 동시에 받은 두 마리는 앞과 뒤에서 나눠 놓는다. 둘 다 차 있으면 거짓이다.
    public bool TryTakeDropPlace(HeistAntView ant, out Vector2 point)
    {
        int place = System.Array.IndexOf(_droppers, ant);

        if (place < 0)
        {
            place = System.Array.IndexOf(_droppers, null);
        }

        if (place == 1 && _honeyPotCount >= BackDropBlockCount && _droppers[1] == null)
        {
            place = -1;
        }

        point = place == 1 ? Center + (s_backDropOffset * _sizeRatio) : HeadPoint;

        if (place < 0)
        {
            return false;
        }

        _droppers[place] = ant;

        return true;
    }

    public void LeaveDropPlace(HeistAntView ant)
    {
        int place = System.Array.IndexOf(_droppers, ant);

        if (place >= 0)
        {
            _droppers[place] = null;
        }
    }

    // 행운을 문 개미의 돈이 나올 때까지 다른 개미는 행운을 보이지 않는다.
    public bool TryTakeLuck() => _passage.TryTakeLuck();

    public void ReleaseLuck() => _passage.ReleaseLuck();

    public void Drop(Vector2 from, decimal amount, Sprite art, BiteLuck luck)
    {
        int index = FindIdle();
        Piece piece = _pieces[index];
        piece.From = from;
        piece.Amount = amount;
        piece.Art = art;
        piece.Luck = luck;
        piece.Renderer.sprite = art;
        piece.Age = 0f;
        float distance = Vector2.Distance(from, Center + (s_enterOffset * _sizeRatio));
        piece.EnterSeconds = Mathf.Clamp(distance / ThrowSpeed, EnterSeconds, FarthestEnterSeconds);
        piece.Renderer.enabled = true;
        _pieces[index] = piece;
        AdvancePiece(index, 0f);
    }

    // 들고 온 장물을 기울이는 자리다. 넓은 장물일수록 구멍에서 떨어져 선다.
    public Vector2 FindTipPoint(float lootWidth) => Center + new Vector2((RimGap * _sizeRatio) + (lootWidth * 0.3f), -0.12f);

    // 높이의 절반이 그만큼인 장물이 앞 테두리 아래로 완전히 사라지는 가운데 자리다.
    public Vector2 FindSunkPoint(float halfHeight)
    {
        return Center + (Vector2.down * (((FrontRimDepth + WidenRatio) * _sizeRatio) + halfHeight));
    }

    // 들고 온 장물이 미끄럼틀을 지나는 동안에는 그 앞에 그린다.
    public int FindCarriedOrder(Vector2 point, int order)
    {
        return _slide != null && _slide.Carries(point) ? Mathf.Max(order, _slide.FrontOrder) : order;
    }

    // 부르는 동안 벌어지고, 부르지 않으면 돌아온다.
    public void Widen() => _isWidening = true;

    public void DropLoot(LootLiftView loot, decimal amount) => _passage.DropLoot(loot, amount);

    private Vector2 FindEllipsePoint(float degrees, Vector2 radius)
    {
        float angle = degrees * Mathf.Deg2Rad;

        return Center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
    }

    // 구멍 앞쪽 한가운데에서 끊어, 두 각도 사이가 늘 구멍 뒤쪽을 지나게 한다.
    private float FindDegrees(Vector2 point, Vector2 radius)
    {
        Vector2 offset = (point - Center) / radius;

        return Mathf.Repeat((Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg) + 90f, 360f) - 90f;
    }

    private bool IsOverHole(Vector2 from, Vector2 goal)
    {
        for (float ratio = 0.1f; ratio < 1f; ratio += 0.1f)
        {
            Vector2 offset = (Vector2.Lerp(from, goal, ratio) - Center) / (s_rimRadius * _sizeRatio);

            if (offset.sqrMagnitude < 1f)
            {
                return true;
            }
        }

        return false;
    }

    private void AdvanceWidening(float deltaSeconds)
    {
        _widenRatio = Mathf.MoveTowards(_widenRatio, _isWidening ? 1f : 0f, deltaSeconds / WidenSeconds);
        _isWidening = false;

        for (int i = 0; i < _openingParts.Length; i++)
        {
            float widened = 1f + (WidenRatio * Mathf.SmoothStep(0f, 1f, _widenRatio));
            Vector3 pressed = new(widened * (1f + (Squash * 0.4f)), widened * (1f - Squash), 1f);
            _openingParts[i].localScale = Vector3.Scale(_openingScales[i], pressed);
        }
    }

    private int FindIdle()
    {
        for (int i = 0; i < _pieces.Count; i++)
        {
            if (!_pieces[i].Renderer.enabled)
            {
                return i;
            }
        }

        SpriteRenderer renderer = new GameObject("FallingPiece").AddComponent<SpriteRenderer>();
        // 구멍이 커져도 조각은 커지지 않게 구멍 밖에 둔다.
        renderer.transform.SetParent(transform.parent);
        _pieces.Add(new Piece { Renderer = renderer });

        return _pieces.Count - 1;
    }

    // 구멍 안에 들어선 뒤부터 가려서, 앞 테두리 아래 바닥에 조각이 비치지 않게 한다.
    private void AdvancePiece(int index, float deltaSeconds)
    {
        Piece piece = _pieces[index];

        if (!piece.Renderer.enabled)
        {
            return;
        }

        piece.Age += deltaSeconds;
        bool isInside = piece.Age >= piece.EnterSeconds;
        float enter = Mathf.Clamp01(piece.Age / piece.EnterSeconds);
        float sink = Mathf.Clamp01((piece.Age - piece.EnterSeconds) / SinkSeconds);
        Vector2 entrance = Center + (s_enterOffset * _sizeRatio);
        var inside = Vector2.Lerp(entrance, Center + (s_sinkOffset * _sizeRatio), sink * sink);
        float height = Vector2.Distance(piece.From, entrance) * ThrowHeightRatio * 4f * enter * (1f - enter);
        Vector2 position = isInside ? inside : Vector2.Lerp(piece.From, entrance, enter) + (Vector2.up * height);

        float side = piece.From.x > entrance.x ? 1f : -1f;
        piece.Renderer.transform.position = position;
        piece.Renderer.transform.rotation = Quaternion.Euler(0f, 0f, piece.Age * TumbleSpeed * side);
        float size = piece.Luck.HasFlag(BiteLuck.Big) ? AntCargo.BigSize : 1f;
        piece.Renderer.transform.localScale = Vector3.one * (_pieceScale * size * Mathf.Lerp(1f, 0.7f, sink));
        piece.Renderer.color = Color.Lerp(Color.white, new Color(0.35f, 0.25f, 0.2f), sink);
        piece.Renderer.maskInteraction = isInside ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        piece.Renderer.sortingOrder = isInside ? _insideOrder : FallingOrder;

        if (sink >= 1f)
        {
            _passage.Drop(piece.Amount, piece.Art, piece.Luck);
            piece.Amount = 0m;
            piece.Renderer.enabled = false;
        }

        _pieces[index] = piece;
    }
}
