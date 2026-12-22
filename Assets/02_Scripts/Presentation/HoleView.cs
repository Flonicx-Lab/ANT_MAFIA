using System.Collections.Generic;
using UnityEngine;

// 구멍 하나의 앞 줄 자리와 드나드는 길, 구멍 속으로 떨어져 통로로 넘어가는 조각을 맡는다.
public class HoleView : MonoBehaviour
{
    public const int QueueCapacity = 30;
    public const int SinkingOrder = 590; // 구멍 위쪽만 남기는 마스크가 자르는 순서다

    private const int ShortRows = 3;
    private const int ShortColumns = 4;
    private const int LongColumns = 6;
    private const int LongFirstColumn = -3;
    private const float ColumnGap = 0.89f;
    private const float RowGap = 0.583f;
    private const float QueueEntryX = 4.35f;
    private const float NearDistance = 1.6f;
    private const float SameColumn = 0.05f;
    private const float EnterSeconds = 0.1f;
    private const float SinkSeconds = 0.15f;
    private const int FallingOrder = 600;
    private const float WidenRatio = 0.3f;
    private const float WidenSeconds = 0.2f;
    private const float RimGap = 1.5f;
    private const float BaseOpeningWidth = 1.9f;
    private const float FrontRimDepth = 0.5f;
    // 아래는 모두 구멍 가운데에서 잰 자리다.
    private static readonly Vector2 s_headOffset = new(1.25f, -0.125f);
    private static readonly Vector2 s_exitOffset = new(1.85f, -0.6f);
    private static readonly Vector2 s_exitTurnOffset = new(4.42f, -0.51f);
    private static readonly Vector2 s_backDropOffset = new(0.85f, 0.5f);
    private static readonly Vector2 s_enterOffset = new(0.42f, -0.04f);
    private static readonly Vector2 s_sinkOffset = new(0.3f, -0.5f);
    private static readonly Vector2 s_emergeOffset = new(0.3f, -0.1f);

    [SerializeField] private PassageView _passage;
    [SerializeField] private Sprite _pieceArt;
    [SerializeField] private float _pieceScale = 0.044f;
    [SerializeField] private int _insideOrder = -1005; // 어두운 속보다 앞, 테두리보다 뒤다
    [SerializeField] private Transform[] _openingParts; // 큰 장물이 들어갈 때 함께 벌어진다

    private readonly List<Piece> _pieces = new();
    private readonly HeistAntView[] _droppers = new HeistAntView[2]; // 줄 맨 앞, 구멍 뒤쪽 순서다
    private int _emergeCount;
    private Vector3[] _openingScales;
    private float _widenRatio;
    private bool _isWidening;
    private float _sizeRatio = 1f;

    private struct Piece
    {
        public SpriteRenderer Renderer;
        public Vector2 From;
        public decimal Amount;
        public float Age;
    }

    // 맨 앞자리에서 놓는 개미가 비킬 때까지 줄은 한 칸 뒤에 선다.
    public int QueueShift => _droppers[0] == null ? 0 : 1;

    // 구멍에 놓였지만 아직 동전이 되지 않은 돈이다.
    public decimal ArrivingAmount
    {
        get
        {
            decimal amount = _passage.FallingAmount;

            foreach (Piece piece in _pieces)
            {
                amount += piece.Amount;
            }

            return amount;
        }
    }

    // 장물의 처진 끝이 들어서는 곳이다.
    public Vector2 EntryPoint => Center + (new Vector2(0.15f, -0.1f) * _sizeRatio);

    public float OpeningWidth => BaseOpeningWidth * _sizeRatio;

    private Vector2 Center => transform.position;

    // 구멍이 커지면 줄의 첫자리와 줄이 그만큼 함께 밀린다.
    private Vector2 QueueHead => Center + (s_headOffset * _sizeRatio);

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

    // 처음 크기에 대한 비율이다.
    public void Resize(float ratio)
    {
        _sizeRatio = ratio;
        transform.localScale = new Vector3(ratio, ratio, 1f);
    }

    // 잇달아 나오는 개미가 포개지지 않게 좌우로 번갈아 나온다.
    public Vector2 PickEmergePoint()
    {
        float side = _emergeCount++ % 2 == 0 ? 1f : -1f;

        return Center + (new Vector2(s_emergeOffset.x * side, s_emergeOffset.y) * _sizeRatio);
    }

    // 줄은 구멍에서 오른쪽으로 뻗고 위로 꺾인다. 구멍보다 위로 올라간 줄은 왼쪽 끝까지 쓴다.
    public Vector2 FindQueuePoint(int index)
    {
        int row = FindRow(index);
        bool isShort = row < ShortRows;
        int columns = isShort ? ShortColumns : LongColumns;
        int step = isShort ? index % ShortColumns : (index - (ShortRows * ShortColumns)) % LongColumns;
        int firstColumn = isShort ? 0 : LongFirstColumn;
        int column = firstColumn + (IsLeftward(row) ? columns - 1 - step : step);

        return QueueHead + new Vector2(column * ColumnGap, row * RowGap);
    }

    public float FindQueueFacing(int index) => IsLeftward(FindRow(index)) ? 1f : -1f;

    // 왼쪽으로 뻗는 줄의 끝에는 비어 있는 윗줄을 지나 내려선다. 선 개미를 뚫고 가지 않는다.
    public void AddQueuePath(List<Vector2> path, Vector2 from, int index)
    {
        Vector2 goal = FindQueuePoint(index);
        int row = FindRow(index);

        if (IsLeftward(row))
        {
            float laneY = goal.y + RowGap;
            float entryX = QueueHead.x + (QueueEntryX - s_headOffset.x);

            if (from.x > entryX + SameColumn)
            {
                path.Add(new Vector2(entryX, laneY));
            }

            if (from.x > goal.x + SameColumn)
            {
                path.Add(new Vector2(goal.x, laneY));
            }
        }

        path.Add(goal);
    }

    public bool IsNear(Vector2 point) => Vector2.Distance(point, QueueHead) < NearDistance * _sizeRatio;

    // 나가는 개미는 줄 아래로 비켜 간다. 위쪽 장물에는 줄의 오른쪽 끝을 돌아서 간다.
    public void AddExitPath(List<Vector2> path, Vector2 goal)
    {
        Vector2 exit = Center + (s_exitOffset * _sizeRatio);
        path.Add(exit);

        if (goal.y < exit.y)
        {
            return;
        }

        Vector2 turn = QueueHead + (s_exitTurnOffset - s_headOffset);
        path.Add(turn);

        if (goal.x < turn.x)
        {
            path.Add(new Vector2(turn.x, goal.y));
        }
    }

    // 거의 동시에 받은 두 마리는 앞과 뒤에서 나눠 놓는다. 둘 다 차 있으면 거짓이다.
    public bool TryTakeDropPlace(HeistAntView ant, out Vector2 point)
    {
        int place = System.Array.IndexOf(_droppers, ant);

        if (place < 0)
        {
            place = System.Array.IndexOf(_droppers, null);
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

    public void Drop(Vector2 from, decimal amount)
    {
        int index = FindIdle();
        Piece piece = _pieces[index];
        piece.From = from;
        piece.Amount = amount;
        piece.Age = 0f;
        piece.Renderer.enabled = true;
        _pieces[index] = piece;
        AdvancePiece(index, 0f);
    }

    // 들고 온 장물을 기울이는 자리다. 넓은 장물일수록 구멍에서 떨어져 선다.
    public Vector2 FindTipPoint(float lootWidth) => Center + new Vector2((RimGap * _sizeRatio) + (lootWidth * 0.3f), -0.12f);

    // 그 두께의 장물이 앞 테두리 아래로 완전히 사라지는 자리다.
    public Vector2 FindSunkPoint(float lootHeight) => EntryPoint + (Vector2.down * ((FrontRimDepth * _sizeRatio) + lootHeight));

    // 부르는 동안 벌어지고, 부르지 않으면 돌아온다.
    public void Widen() => _isWidening = true;

    public void DropLoot(LootLiftView loot, decimal amount) => _passage.DropLoot(loot, amount);

    private static int FindRow(int index)
    {
        int shortCount = ShortRows * ShortColumns;

        return index < shortCount ? index / ShortColumns : ShortRows + ((index - shortCount) / LongColumns);
    }

    private static bool IsLeftward(int row) => row % 2 == 1;

    private void AdvanceWidening(float deltaSeconds)
    {
        _widenRatio = Mathf.MoveTowards(_widenRatio, _isWidening ? 1f : 0f, deltaSeconds / WidenSeconds);
        _isWidening = false;

        for (int i = 0; i < _openingParts.Length; i++)
        {
            _openingParts[i].localScale = _openingScales[i] * (1f + (WidenRatio * Mathf.SmoothStep(0f, 1f, _widenRatio)));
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
        renderer.sprite = _pieceArt;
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
        bool isInside = piece.Age >= EnterSeconds;
        float enter = Mathf.Clamp01(piece.Age / EnterSeconds);
        float sink = Mathf.Clamp01((piece.Age - EnterSeconds) / SinkSeconds);
        Vector2 entrance = Center + (s_enterOffset * _sizeRatio);
        var inside = Vector2.Lerp(entrance, Center + (s_sinkOffset * _sizeRatio), sink * sink);
        Vector2 position = isInside ? inside : Vector2.Lerp(piece.From, entrance, enter);

        piece.Renderer.transform.position = position;
        piece.Renderer.transform.localScale = Vector3.one * (_pieceScale * Mathf.Lerp(1f, 0.7f, sink));
        piece.Renderer.color = Color.Lerp(Color.white, new Color(0.35f, 0.25f, 0.2f), sink);
        piece.Renderer.maskInteraction = isInside ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        piece.Renderer.sortingOrder = isInside ? _insideOrder : FallingOrder;

        if (sink >= 1f)
        {
            _passage.Drop(piece.Amount);
            piece.Amount = 0m;
            piece.Renderer.enabled = false;
        }

        _pieces[index] = piece;
    }
}
