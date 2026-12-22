using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 꿀단지개미 한 마리가 구멍 옆에서 건네받은 조각을 배에 모았다가 한꺼번에 쏟는 모습을 맡는다.
public class HoneyPotAntView : MonoBehaviour
{
    private const float HoldSeconds = 1.5f;
    private const float CatchSeconds = 0.22f;
    private const float CatchHeight = 0.55f;
    private const float PourGapSeconds = 0.07f;
    private const float WalkSpeed = 3f;
    private const float SwellSpeed = 5f;
    private const float FullArtRatio = 0.4f; // 배가 이만큼 차면 부푼 그림으로 바꾼다
    private const float SlimLargestSize = 1.3f;
    private const float FullSmallestSize = 0.7f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SortingGroup _sorting;
    [SerializeField] private SpriteRenderer _abdomen;
    [SerializeField] private Sprite _slimArt;
    [SerializeField] private Sprite _fullArt;
    [SerializeField] private SpriteRenderer[] _caughtPieces; // 배에 담는 짐 수만큼 둔다
    [SerializeField] private float _size = 1.1f;
    [SerializeField] private Vector2 _mouthOffset = new(0.37f, 0.275f);

    private readonly List<Load> _loads = new();
    private AntWalker _walker;
    private HoleView _hole;
    private int _index;
    private int _reservedCount;
    private float _heldSeconds;
    private float _pourSeconds;
    private float _bellyRatio;
    private bool _isPouring;

    private struct Load
    {
        public Vector2 From;
        public decimal Amount;
        public Sprite Art;
        public float Age;
    }

    // 이미 주기로 한 짐까지 세어 넘치지 않게 한다.
    public bool HasRoom => !_isPouring && _heldSeconds < HoldSeconds
        && _reservedCount + _loads.Count < _caughtPieces.Length;

    public Vector2 Position => _walker.Position;

    // 받았지만 아직 구멍에 쏟지 않은 돈이다.
    public decimal ArrivingAmount
    {
        get
        {
            decimal amount = 0m;

            foreach (Load load in _loads)
            {
                amount += load.Amount;
            }

            return amount;
        }
    }

    private Vector2 MouthPosition => transform.TransformPoint(_mouthOffset);

    private void Awake()
    {
        _walker = new AntWalker(_body, _sorting, _size);
        _body.ShowPieces(0);

        foreach (SpriteRenderer piece in _caughtPieces)
        {
            piece.enabled = false;
        }
    }

    public void Begin(HoleView hole, int index)
    {
        _hole = hole;
        _index = index;
        _walker.PlaceAt(hole.FindHoneyPotPoint(index));
    }

    public void EmergeAt(Vector2 position, Vector2 holeCenter) => _walker.EmergeAt(position, holeCenter);

    public void Reserve() => _reservedCount++;

    // 자리를 맡아 둔 짐을 받는다. 조각은 건넨 개미의 입에서 날아온다.
    public void Catch(Vector2 from, decimal amount, Sprite art)
    {
        _reservedCount--;
        _loads.Add(new Load { From = from, Amount = amount, Art = art });
    }

    public void Follow(float deltaSeconds)
    {
        _body.Stand();
        StayByHole(deltaSeconds);
        bool isCatching = AdvanceLoads(deltaSeconds);
        AdvancePouring(deltaSeconds, isCatching);
        _body.SetMouthOpen(isCatching || _isPouring);
        ShowBelly(deltaSeconds);
        _walker.Present(deltaSeconds);
    }

    // 구멍이 커지면 자리도 밀리므로 매번 다시 찾아간다.
    private void StayByHole(float deltaSeconds)
    {
        Vector2 place = _hole.FindHoneyPotPoint(_index);
        _walker.Route.Clear();
        _hole.AddAround(_walker.Route.Points, _walker.Position, place);
        _walker.Route.Points.Add(place);

        if (_walker.Walk(WalkSpeed * deltaSeconds))
        {
            _walker.Face(_hole.transform.position.x - place.x);
            _body.Idle(Time.time + _index);
        }
    }

    // 아직 날아오는 조각이 있으면 참이다.
    private bool AdvanceLoads(float deltaSeconds)
    {
        bool isCatching = false;

        for (int i = 0; i < _caughtPieces.Length; i++)
        {
            bool isFlying = i < _loads.Count && _loads[i].Age < CatchSeconds;
            _caughtPieces[i].enabled = isFlying;

            if (!isFlying)
            {
                continue;
            }

            Load load = _loads[i];
            load.Age += deltaSeconds;
            _loads[i] = load;
            float progress = Mathf.Clamp01(load.Age / CatchSeconds);
            var position = Vector2.Lerp(load.From, MouthPosition, progress);
            position.y += CatchHeight * 4f * progress * (1f - progress);
            _caughtPieces[i].transform.position = position;
            _caughtPieces[i].sprite = load.Art;
            isCatching = true;
        }

        return isCatching;
    }

    // 첫 짐을 받은 때부터 센다. 날아오는 조각과 주기로 한 조각은 마저 받고 쏟는다.
    private void AdvancePouring(float deltaSeconds, bool isCatching)
    {
        if (_loads.Count == 0)
        {
            _heldSeconds = 0f;
            _isPouring = false;
            return;
        }

        _heldSeconds += deltaSeconds;
        bool isFull = _loads.Count == _caughtPieces.Length;
        _isPouring |= (isFull || _heldSeconds >= HoldSeconds) && !isCatching && _reservedCount == 0;

        if (!_isPouring)
        {
            return;
        }

        _body.Bow();
        _pourSeconds += deltaSeconds;

        if (_pourSeconds >= PourGapSeconds)
        {
            _pourSeconds = 0f;
            _hole.Drop(MouthPosition, _loads[^1].Amount, _loads[^1].Art);
            _loads.RemoveAt(_loads.Count - 1);
        }
    }

    private void ShowBelly(float deltaSeconds)
    {
        int swallowedCount = 0;

        foreach (Load load in _loads)
        {
            swallowedCount += load.Age >= CatchSeconds ? 1 : 0;
        }

        float goal = swallowedCount / (float)_caughtPieces.Length;
        _bellyRatio = Mathf.MoveTowards(_bellyRatio, goal, SwellSpeed * deltaSeconds);
        bool isFull = _bellyRatio >= FullArtRatio;
        float size = isFull
            ? Mathf.Lerp(FullSmallestSize, 1f, (_bellyRatio - FullArtRatio) / (1f - FullArtRatio))
            : Mathf.Lerp(1f, SlimLargestSize, _bellyRatio / FullArtRatio);
        _abdomen.sprite = isFull ? _fullArt : _slimArt;
        _abdomen.transform.localScale = new Vector3(size, size, 1f);
    }
}
