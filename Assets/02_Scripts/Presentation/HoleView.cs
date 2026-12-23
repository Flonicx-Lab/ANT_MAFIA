using System.Collections.Generic;
using UnityEngine;

// 구멍 하나의 둘레에 모이는 자리, 구멍 속으로 떨어져 통로로 넘어가는 조각을 맡는다.
public class HoleView : MonoBehaviour
{
    public const int QueueCapacity = 48; // 일개미, 장수개미, 날개개미를 모두 산 수다
    public const int SinkingOrder = 590; // 구멍 위쪽만 남기는 마스크가 자르는 순서다

    private const int MaxRings = 16;
    private const int ArcStartDegrees = -8;
    private const int ArcEndDegrees = 188;
    private const float NearDistance = 3f;
    // 아래는 모두 개미 발 사이의 거리다. 몸통이 겹치지 않는 값이다.
    private const float SlotWidth = 0.9f;
    private const float SlotHeight = 0.5f;
    private const float HoneyPotWidth = 1.2f; // 몸이 큰 장수개미가 서도 배를 덮지 않는 값이다
    private const float HoneyPotHeight = 0.75f;
    private const float EdgeMargin = 0.45f;
    private const float LootSideGap = 0.25f;
    private const float LootBelow = 0.25f;
    private const float LootAbove = 0.55f;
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
    private static readonly Vector2 s_ringRadius = new(1.8f, 1f); // 처음 크기 구멍의 안쪽 겹이다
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
    private readonly List<Vector2> _slots = new(QueueCapacity);
    private IReadOnlyList<LootBiteView> _loots;
    private Rect _standArea;
    private readonly HeistAntView[] _droppers = new HeistAntView[2]; // 줄 맨 앞, 구멍 뒤쪽 순서다
    private int _emergeCount;
    private Vector3[] _openingScales;
    private float _widenRatio;
    private bool _isWidening;
    private float _sizeRatio = 1f;
    private int _honeyPotCount;
    private HoleView _neighbor;
    private Vector2 _neighborCenter;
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

    // 맨 앞자리에서 놓는 개미가 비킬 때까지 줄은 한 칸 뒤에 선다.
    public int QueueShift => _droppers[0] == null ? 0 : 1;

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

    // 가장자리가 눌려 납작해진 정도다. 음수면 위로 솟는다.
    public float Squash { private get; set; }

    // 구멍이 커지면 줄의 첫자리와 줄이 그만큼 함께 밀린다.
    private Vector2 QueueHead => Center + ((_slide == null ? s_headOffset : s_headBesideSlide) * _sizeRatio);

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

    // 무리는 장물 자리를 덮지 않는다.
    public void Avoid(IReadOnlyList<LootBiteView> loots)
    {
        _loots = loots;
        _slots.Clear();
    }

    // 처음 크기에 대한 비율과 개미가 설 수 있는 범위다. 달라지면 모이는 자리를 다시 잡는다.
    public void Resize(float ratio, Rect standArea)
    {
        if (!Mathf.Approximately(ratio, _sizeRatio) || standArea != _standArea)
        {
            _slots.Clear();
        }

        _sizeRatio = ratio;
        _standArea = standArea;
        transform.localScale = new Vector3(ratio, ratio, 1f);
    }

    // 구멍이 둘이면 저마다 가까운 쪽 땅에만 무리를 세운다.
    public void ShareWith(HoleView neighbor)
    {
        if (_neighbor != neighbor || _neighborCenter != neighbor.Center)
        {
            _neighbor = neighbor;
            _neighborCenter = neighbor.Center;
            _slots.Clear();
        }
    }

    public void MakeRoomFor(SlideView slide)
    {
        if (_slide != slide)
        {
            _slide = slide;
            _slots.Clear();
        }
    }

    // 기다리는 무리는 꿀단지개미의 바깥에 선다.
    public void ReserveHoneyPots(int count)
    {
        _honeyPotCount = count;
        _slots.Clear();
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

    // 0번은 놓는 자리다. 뒤 번호는 안쪽 겹부터 반원으로 차고 넘치면 바깥 겹이 생긴다.
    public Vector2 FindQueuePoint(int index)
    {
        if (_slots.Count == 0)
        {
            BuildSlots();
        }

        return _slots[Mathf.Min(index, _slots.Count - 1)];
    }

    // 모인 개미는 구멍을 바라본다.
    public float FindQueueFacing(int index) => FindQueuePoint(index).x > Center.x ? -1f : 1f;

    // 곧장 가면 구멍 위를 지나는 길은 구멍 뒤쪽으로 돌아간다.
    public void AddAround(List<Vector2> path, Vector2 from, Vector2 goal)
    {
        Vector2 radius = s_rimRadius * _sizeRatio;

        for (float ratio = 0.1f; ratio < 1f; ratio += 0.1f)
        {
            Vector2 offset = Vector2.Lerp(from, goal, ratio) - Center;

            if ((offset / radius).sqrMagnitude < 1f)
            {
                // 꿀단지개미가 서 있으면 그 바깥으로 돈다.
                float gap = _honeyPotCount > 0 ? s_honeyPotGap.y + HoneyPotHeight : SlotHeight * 0.5f;
                path.Add(Center + new Vector2(0f, radius.y + gap));
                return;
            }
        }
    }

    // 큰 장물이 들어가며 벌어진 구멍 위에 서 있던 개미가 테두리 밖으로 물러설 자리다.
    public Vector2 StepOff(Vector2 point, float deltaSeconds)
    {
        Vector2 radius = s_rimRadius * (_sizeRatio * (1f + (WidenRatio * _widenRatio)));
        Vector2 offset = (point - Center) / radius;

        return offset.sqrMagnitude is 0f or >= 1f
            ? point
            : Vector2.MoveTowards(point, Center + (offset.normalized * radius), StepOffSpeed * deltaSeconds);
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

        point = place == 1 ? Center + (s_backDropOffset * _sizeRatio) : FindQueuePoint(0);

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

    // 부르는 동안 벌어지고, 부르지 않으면 돌아온다.
    public void Widen() => _isWidening = true;

    public void DropLoot(LootLiftView loot, decimal amount) => _passage.DropLoot(loot, amount);

    private void BuildSlots()
    {
        _slots.Add(QueueHead);

        for (int ring = 0; ring < MaxRings && _slots.Count < QueueCapacity; ring++)
        {
            Vector2 radius = (s_ringRadius * _sizeRatio) + (new Vector2(SlotWidth, SlotHeight) * ring);

            for (int swept = 0; swept <= ArcEndDegrees - ArcStartDegrees && _slots.Count < QueueCapacity; swept += 2)
            {
                // 겹마다 도는 쪽을 바꾼다. 늘 한쪽에서 시작하면 한 칸 당길 때 구멍 반대편까지 걸어야 한다.
                int degrees = ring % 2 == 0 ? ArcStartDegrees + swept : ArcEndDegrees - swept;
                float angle = degrees * Mathf.Deg2Rad;
                Vector2 point = Center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);

                if (IsOpen(point))
                {
                    _slots.Add(point);
                }
            }
        }
    }

    private static bool IsWithin(Vector2 gap, float width, float height)
    {
        return Mathf.Abs(gap.x) < width && Mathf.Abs(gap.y) < height;
    }

    private bool IsOpen(Vector2 point)
    {
        if (point.x < _standArea.xMin + EdgeMargin || point.x > _standArea.xMax || point.y > _standArea.yMax)
        {
            return false;
        }

        if ((_slide != null && _slide.Area.Contains(point)) || IsNeighborCloser(point))
        {
            return false;
        }

        foreach (Vector2 slot in _slots)
        {
            if (IsWithin(slot - point, SlotWidth, SlotHeight))
            {
                return false;
            }
        }

        for (int i = 0; i < _honeyPotCount; i++)
        {
            if (IsWithin(FindHoneyPotPoint(i) - point, HoneyPotWidth, HoneyPotHeight))
            {
                return false;
            }
        }

        foreach (LootBiteView loot in _loots)
        {
            Vector2 offset = point - (Vector2)loot.transform.position;
            float above = Mathf.Max(LootAbove, loot.WholeSize.y * 0.5f);

            if (Mathf.Abs(offset.x) < loot.WholeHalfWidth + LootSideGap && offset.y > -LootBelow && offset.y < above)
            {
                return false;
            }
        }

        return true;
    }

    // 두 무리의 경계에서 몸이 겹치지 않게 몸 하나만큼 비운다.
    private bool IsNeighborCloser(Vector2 point)
    {
        if (_neighbor == null)
        {
            return false;
        }

        float own = ((point - Center) / (s_ringRadius * _sizeRatio)).magnitude;
        float other = ((point - _neighbor.Center) / (s_ringRadius * _neighbor._sizeRatio)).magnitude;

        return own + (SlotWidth * 0.5f / s_ringRadius.x) > other;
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
