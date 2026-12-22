using System.Collections.Generic;
using UnityEngine;

// 통로로 굴러떨어진 조각을 받침에 닿는 순간 동전으로 바꾼다. 그 충격에 받침이 눌리고 상인이 고개를 끄덕인다.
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
    // 통로의 위 끝에서 잰 자리다. 시작은 마스크에 가려진 곳이다.
    private static readonly Vector2 s_topOffset = new(0f, 0.25f);
    private static readonly Vector2 s_bottomOffset = new(0f, -2f);

    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private Sprite _pieceArt;
    [SerializeField] private float _pieceScale = 0.055f;
    [SerializeField] private int _pieceOrder = -1865; // 받침보다 앞이고 통로 마스크가 자르는 순서다
    [SerializeField] private Transform _receiver;
    [SerializeField] private float _receiverHalfHeight = 0.42f; // 눌려도 밑면이 바닥에 붙어 있게 한다
    [SerializeField] private Transform _merchant;

    private readonly List<Piece> _pieces = new();
    private Vector3 _receiverPosition;
    private Vector3 _receiverScale;
    private Vector3 _merchantPosition;
    private Quaternion _merchantRotation;
    private float _pressRatio;
    private bool _isPressing;

    private struct Piece
    {
        public SpriteRenderer Renderer;
        public decimal Amount;
        public float Age;
    }

    public decimal FallingAmount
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

    private void Awake()
    {
        _receiverPosition = _receiver.localPosition;
        _receiverScale = _receiver.localScale;
        _merchantPosition = _merchant.localPosition;
        _merchantRotation = _merchant.localRotation;
    }

    private void Update()
    {
        for (int i = 0; i < _pieces.Count; i++)
        {
            AdvancePiece(i, Time.deltaTime);
        }

        AdvancePress(Time.deltaTime);
    }

    public void Drop(decimal amount)
    {
        int index = FindIdle();
        Piece piece = _pieces[index];
        piece.Amount = amount;
        piece.Age = 0f;
        piece.Renderer.enabled = true;
        _pieces[index] = piece;
        AdvancePiece(index, 0f);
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

        SpriteRenderer renderer = new GameObject("RollingPiece").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform);
        renderer.transform.localScale = Vector3.one * _pieceScale;
        renderer.sprite = _pieceArt;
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
            _coins.Launch(piece.Amount, position);
            piece.Amount = 0m;
            piece.Renderer.enabled = false;
            _isPressing = true;
        }

        _pieces[index] = piece;
    }

    // 조각이 몰려도 떨리지 않게 처음 자세로 돌아가지 않고 지금 눌린 데서 다시 누른다.
    private void AdvancePress(float deltaSeconds)
    {
        float goal = _isPressing ? 1f : 0f;
        _pressRatio = Mathf.MoveTowards(_pressRatio, goal, deltaSeconds / (_isPressing ? PressSeconds : ReleaseSeconds));
        _isPressing &= _pressRatio < 1f;

        float press = Mathf.SmoothStep(0f, 1f, _pressRatio);
        float squash = SquashRatio * press;
        _receiver.localPosition = _receiverPosition + (Vector3.down * (_receiverHalfHeight * squash));
        _receiver.localScale = Vector3.Scale(_receiverScale, new Vector3(1f + (squash * 0.4f), 1f - squash, 1f));
        _merchant.localPosition = _merchantPosition + (Vector3.down * (NodDrop * press));
        _merchant.localRotation = _merchantRotation * Quaternion.Euler(0f, 0f, NodDegrees * press);
    }
}
