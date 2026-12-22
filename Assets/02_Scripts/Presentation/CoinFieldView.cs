using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 바닥의 동전을 엔진의 바닥 돈과 맞추고 마우스가 쓸고 간 동전을 줍는다.
public class CoinFieldView : MonoBehaviour
{
    private const int MaxCoins = 60;
    private const int LandingTries = 8;
    private const float JoinDistance = 0.02f;
    private const float PopHeight = 0.5f;
    private const float BundleMargin = 0.35f; // 돈다발이 값표를 가리지 않게 한다
    private const float PullDistance = 0.8f; // 빨리 쓸고 간 마우스까지 화면을 가로질러 날지 않게 한다
    private const decimal SmallestAmount = 0.01m;

    [SerializeField] private Camera _camera;
    [SerializeField] private CoinView _coinPrefab;
    [SerializeField] private CoinView _bundlePrefab;
    [SerializeField] private Transform _hole;
    [SerializeField] private PickupAmountView _amounts;
    [SerializeField] private PickupHintView _hint;

    [Header("동전이 누울 땅과 비워 둘 구멍 값표 자리")]
    [SerializeField] private Rect _ground;
    [SerializeField] private Rect _priceTag;

    private readonly List<CoinView> _coins = new();
    private readonly List<CoinView> _lying = new(); // 먼저 누운 동전이 앞이다
    private readonly Stack<CoinView> _idle = new();
    private HeistGame _game;
    private Vector2 _lastPointer;
    private bool _hasLastPointer;
    private bool _isHintPending;
    private float _homeSize;
    private float _keptRatio = 1f;

    // 처음 화면보다 몇 배 넓게 보고 있는지다. 화면에서의 크기와 거리를 지킬 때 곱한다.
    private float ViewRatio => _camera.orthographicSize / _homeSize;

    private void Awake()
    {
        _homeSize = _camera.orthographicSize;
    }

    public void Begin(HeistGame game, bool isNewRun)
    {
        _game = game;
        _isHintPending = isNewRun;
    }

    public void Launch(decimal amount, Vector2 from)
    {
        Rent().Launch(amount, from, PickLanding());
    }

    // 통째로 든 장물의 값이다. 다른 동전과 합치지 않고 하나로 둔다.
    public void LaunchBundle(decimal amount, Vector2 from)
    {
        CoinView bundle = Instantiate(_bundlePrefab, transform);
        bundle.Begin(_hole);
        bundle.ViewRatio = ViewRatio;
        bundle.Launch(amount, from, PickEmptiest(BundleMargin));
        _coins.Add(bundle);
    }

    // 엔진과 개미가 이번 프레임을 마친 뒤 부른다. 아직 동전이 되지 않은 돈을 받아 바닥 돈과 견준다.
    public void Follow(float deltaSeconds, decimal arrivingAmount)
    {
        // 동전과 글자는 지하 묶음 아래라 크기는 저절로 화면에서 같고, 월드 거리만 비율을 곱한다.
        _hint.ViewRatio = ViewRatio;
        KeepScreenPlaces();
        AdvanceCoins(deltaSeconds);
        MatchGroundMoney(arrivingAmount);
        SweepPointer();
    }

    // 화면이 멀어져도 누운 동전이 구멍 위로 몰리지 않게, 구멍에서 같은 비율로 벌린다.
    private void KeepScreenPlaces()
    {
        if (Mathf.Approximately(ViewRatio, _keptRatio))
        {
            return;
        }

        float factor = ViewRatio / _keptRatio;
        _keptRatio = ViewRatio;
        _coins.ForEach(coin => coin.Spread(_hole.position, factor));
        _hint.Spread(_hole.position, factor);
    }

    private void AdvanceCoins(float deltaSeconds)
    {
        for (int i = _coins.Count - 1; i >= 0; i--)
        {
            CoinView coin = _coins[i];
            CoinState previous = coin.State;
            coin.Advance(deltaSeconds);

            if (previous == CoinState.Flying && coin.State == CoinState.Bouncing)
            {
                JoinLyingCoin(coin);
            }

            if (previous == CoinState.Bouncing && coin.State == CoinState.Lying)
            {
                AddLying(coin);
            }

            if (coin.State == CoinState.Idle)
            {
                _coins.RemoveAt(i);
                Retire(coin);
            }
        }
    }

    private void Retire(CoinView coin)
    {
        coin.Hide();

        if (coin.IsBundle)
        {
            Destroy(coin.gameObject);
            return;
        }

        _idle.Push(coin);
    }

    // 바닥이 가득 찼을 때 누운 동전 자리로 보낸 동전만 여기서 합쳐진다.
    private void JoinLyingCoin(CoinView coin)
    {
        CoinView lying = coin.IsBundle ? null : FindNearestLying(coin.Landing);

        if (lying != null && Vector2.Distance(lying.Landing, coin.Landing) < JoinDistance)
        {
            lying.Absorb(coin.Amount);
            coin.Hide();
        }
    }

    private void AddLying(CoinView coin)
    {
        _lying.Add(coin);

        if (_isHintPending)
        {
            _isHintPending = false;
            _hint.Show(coin.Landing);
        }
    }

    // 화면의 돈이 모자라면 동전을 놓고, 수금개미가 주워 남으면 먼저 누운 동전부터 뺀다.
    // 뺄 동전이 아직 오는 중이면 누운 뒤의 프레임에서 빠진다.
    private void MatchGroundMoney(decimal arrivingAmount)
    {
        decimal gap = _game.GroundMoney.Amount - arrivingAmount;

        foreach (CoinView coin in _coins)
        {
            gap -= coin.State == CoinState.Leaving ? 0m : coin.Amount;
        }

        if (gap >= SmallestAmount)
        {
            CoinView coin = Rent();
            coin.Lay(gap, PickLanding());
            _lying.Add(coin);
        }

        while (gap < 0m && _lying.Count > 0)
        {
            CoinView oldest = _lying[0];
            decimal taken = System.Math.Min(-gap, oldest.Amount);
            oldest.Reduce(taken);
            gap += taken;

            if (oldest.Amount == 0m)
            {
                _lying.RemoveAt(0);
                oldest.Leave(oldest.Landing + new Vector2(0f, PopHeight * ViewRatio));
            }
        }
    }

    // 창을 떠났다 돌아온 첫 프레임에는 지난 자리와 잇지 않는다.
    private void SweepPointer()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !Application.isFocused)
        {
            _hasLastPointer = false;
            return;
        }

        Vector2 current = _camera.ScreenToWorldPoint(pointer.position.ReadValue());
        Sweep(_hasLastPointer ? _lastPointer : current, current);
        _lastPointer = current;
        _hasLastPointer = true;
    }

    private void Sweep(Vector2 from, Vector2 to)
    {
        if (_game.IsFinished)
        {
            return;
        }

        for (int i = _lying.Count - 1; i >= 0; i--)
        {
            CoinView coin = _lying[i];

            if (CalculateDistance(coin.Landing, from, to) > coin.PickDistance * ViewRatio)
            {
                continue;
            }

            _lying.RemoveAt(i);
            _amounts.Show(coin.Landing, _game.Collect(coin.Amount), coin.LabelSize);
            coin.Leave(Vector2.MoveTowards(coin.Landing, to, PullDistance * ViewRatio));
            _hint.Hide();
        }
    }

    private static float CalculateDistance(Vector2 point, Vector2 from, Vector2 to)
    {
        Vector2 path = to - from;
        float ratio = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, path) / path.sqrMagnitude) : 0f;

        return Vector2.Distance(point, from + (path * ratio));
    }

    private CoinView Rent()
    {
        if (!_idle.TryPop(out CoinView coin))
        {
            coin = Instantiate(_coinPrefab, transform);
            coin.Begin(_hole);
        }

        coin.ViewRatio = ViewRatio;
        _coins.Add(coin);

        return coin;
    }

    // 여러 자리 가운데 다른 동전과 가장 먼 곳을 골라 고르게 흩는다.
    private Vector2 PickLanding()
    {
        CoinView lying = CountStaying() > MaxCoins ? FindNearestLying(PickGroundPoint(0f)) : null;

        return lying != null ? lying.Landing : PickEmptiest(0f);
    }

    private Vector2 PickEmptiest(float margin)
    {
        Vector2 best = PickGroundPoint(margin);
        float bestGap = MeasureGap(best);

        for (int i = 1; i < LandingTries; i++)
        {
            Vector2 point = PickGroundPoint(margin);
            float gap = MeasureGap(point);

            if (gap > bestGap)
            {
                best = point;
                bestGap = gap;
            }
        }

        return best;
    }

    // 주워져 사라지는 중인 동전과 따로 두는 돈다발은 자리를 차지하지 않는다.
    private int CountStaying()
    {
        int count = 0;

        foreach (CoinView coin in _coins)
        {
            count += coin.State == CoinState.Leaving || coin.IsBundle ? 0 : 1;
        }

        return count;
    }

    // 여유만큼 땅 끝과 값표에서 떨어진 곳을 고른다.
    private Vector2 PickGroundPoint(float margin)
    {
        Vector2 point;
        float left = _ground.xMin + margin;
        float right = _ground.xMax - margin;

        do
        {
            point = new Vector2(Random.Range(left, right), Random.Range(_ground.yMin, _ground.yMax));
        }
        while (point.x > _priceTag.xMin - margin && point.x < _priceTag.xMax + margin
            && point.y > _priceTag.yMin - margin && point.y < _priceTag.yMax + margin);

        // 설정값은 처음 화면의 자리다. 구멍에서 같은 비율로 벌려 화면에서 같은 곳에 눕힌다.
        Vector2 hole = _hole.position;

        return hole + ((point - hole) * ViewRatio);
    }

    private float MeasureGap(Vector2 point)
    {
        float gap = float.MaxValue;

        foreach (CoinView coin in _coins)
        {
            gap = Mathf.Min(gap, Vector2.Distance(coin.Landing, point));
        }

        return gap;
    }

    private CoinView FindNearestLying(Vector2 point)
    {
        CoinView nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (CoinView coin in _lying)
        {
            if (coin.IsBundle)
            {
                continue;
            }

            float distance = Vector2.Distance(coin.Landing, point);

            if (distance < nearestDistance)
            {
                nearest = coin;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
