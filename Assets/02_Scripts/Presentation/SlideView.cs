using System.Collections.Generic;
using UnityEngine;

// 미끄럼틀과 그 위를 굴러 구멍으로 들어가는 짐을 엔진의 짐에 맞춰 보여 준다.
public class SlideView : MonoBehaviour
{
    private const float HopRatio = 0.12f; // 개미 입에서 미끄럼틀로 옮겨지는 동안이다
    private const float WaitGapRatio = 0.09f; // 구멍이 밀리면 끝에서부터 이만큼씩 떨어져 쌓인다
    private const float HighestWaitRatio = 0.2f;
    private const float RollDegrees = 900f;
    private const float PieceScale = 0.044f;
    private const float PieceLift = 0.09f;
    private const int OrderPerUnit = 100;
    private const int PieceOrder = 1;
    private const int AntOrder = 2;

    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private HoleView _hole;
    [SerializeField] private HelperCrew _helpers;
    [SerializeField] private Transform _foot; // 개미가 오르기 시작하는 땅이다
    [SerializeField] private Transform _deck; // 짐을 내려놓는 위 끝이다
    [SerializeField] private Transform[] _path; // 위에서 구멍 쪽으로 짐이 지나는 점이다

    private readonly Queue<Load> _loads = new();
    private readonly List<Piece> _pieces = new();

    private readonly struct Load
    {
        public readonly Vector2 From;
        public readonly Sprite Art;

        public Load(Vector2 from, Sprite art)
        {
            From = from;
            Art = art;
        }
    }

    private struct Piece
    {
        public SlideCargo Cargo;
        public SpriteRenderer Renderer;
        public Vector2 From;
    }

    public Vector2 FootPoint => _foot.position;
    public Vector2 DeckPoint => _deck.position;
    public int AntSortingOrder => _art.sortingOrder + AntOrder;

    // 땅에서 차지하는 자리다. 위쪽은 난간이라 뒤에 선 것을 가릴 뿐이다.
    public Rect Area
    {
        get
        {
            Bounds bounds = _art.bounds;

            return new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y * 0.7f);
        }
    }

    public void Place(Vector2 position, float size)
    {
        transform.position = position;
        transform.localScale = new Vector3(size, size, 1f);
        _art.sortingOrder = -Mathf.RoundToInt(_art.bounds.min.y * OrderPerUnit);
    }

    public bool IsNear(Vector2 point) => Vector2.Distance(point, DeckPoint) < Vector2.Distance(FootPoint, DeckPoint);

    // 개미가 짐을 놓은 순간 부른다. 엔진이 짐을 더한 차례와 같다.
    public void Receive(Vector2 from, Sprite art) => _loads.Enqueue(new Load(from, art));

    // 개미가 모두 움직인 뒤 부른다. 엔진에서 없어진 앞의 짐은 구멍이 받은 것이다.
    public void Follow(IReadOnlyList<SlideCargo> cargos)
    {
        while (_pieces.Count > 0 && (cargos.Count == 0 || cargos[0] != _pieces[0].Cargo))
        {
            DropInHole(_pieces[0]);
            _pieces.RemoveAt(0);
        }

        for (int i = _pieces.Count; i < cargos.Count; i++)
        {
            _pieces.Add(CreatePiece(cargos[i]));
        }

        // 한 프레임이 길어 짝이 맞지 않은 그림이 다음 짐에 밀려 붙지 않게 한다.
        _loads.Clear();

        for (int i = 0; i < _pieces.Count; i++)
        {
            Move(_pieces[i], i);
        }
    }

    private Piece CreatePiece(SlideCargo cargo)
    {
        // 개미가 놓는 모습을 놓쳤으면 위 끝에서 그림 없이 굴린다.
        Load load = _loads.TryDequeue(out Load next) ? next : new Load(DeckPoint, null);
        SpriteRenderer renderer = new GameObject("SlidingPiece").AddComponent<SpriteRenderer>();
        // 미끄럼틀이 커져도 짐은 커지지 않게 밖에 둔다.
        renderer.transform.SetParent(transform.parent);
        renderer.transform.localScale = Vector3.one * PieceScale;
        renderer.sprite = load.Art;

        return new Piece { Cargo = cargo, Renderer = renderer, From = load.From };
    }

    private void Move(Piece piece, int index)
    {
        float progress = 1f - (float)(piece.Cargo.RemainingSeconds / piece.Cargo.TotalSeconds);
        float ratio = Mathf.Min(progress, Mathf.Max(HighestWaitRatio, 1f - (index * WaitGapRatio)));
        Vector2 onSlide = FindPathPoint(Mathf.InverseLerp(HopRatio, 1f, ratio)) + (Vector2.up * PieceLift);
        Vector2 position = ratio < HopRatio ? Vector2.Lerp(piece.From, onSlide, ratio / HopRatio) : onSlide;
        piece.Renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, ratio * RollDegrees));
        piece.Renderer.sortingOrder = _art.sortingOrder + PieceOrder;
    }

    private void DropInHole(Piece piece)
    {
        Vector2 from = piece.Renderer.transform.position;
        Sprite art = piece.Renderer.sprite;
        HoneyPotAntView receiver = _helpers.FindReceiver();
        Destroy(piece.Renderer.gameObject);

        if (receiver == null)
        {
            _hole.Drop(from, piece.Cargo.PaidAmount, art, BiteLuck.None);
            return;
        }

        receiver.Catch(from, piece.Cargo.PaidAmount, art, BiteLuck.None);
    }

    // 내려갈수록 빨라진다.
    private Vector2 FindPathPoint(float ratio)
    {
        float place = ratio * ratio * (_path.Length - 1);
        int index = Mathf.Min((int)place, _path.Length - 2);

        return Vector2.Lerp(_path[index].position, _path[index + 1].position, place - index);
    }
}
