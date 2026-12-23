using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 바닥의 동전을 엔진의 바닥 돈과 맞추고 마우스가 쓸고 간 동전을 줍는다.
public class CoinFieldView : MonoBehaviour
{
    private const int MaxCoins = 60;
    private const float SpilledBundleSize = 0.6f;
    private const decimal SplashShare = 0.4m; // 통째로 든 값에서 동전으로 흩뿌려지는 몫이다
    private const float SplashCount = 5f;
    private const int LandingTries = 8;
    private const float JoinDistance = 0.02f;
    private const float BundleMargin = 0.35f; // 돈다발이 값표를 가리지 않게 한다
    private const float PullDistance = 0.8f; // 빨리 쓸고 간 마우스까지 화면을 가로질러 날지 않게 한다
    private const float HandDistance = 0.5f; // 수금개미의 손이 닿는 거리로, 1280x720에서 36px이다
    private const decimal SmallestAmount = 0.01m;
    // 주울 돈이 없는 수금개미가 서는 자리다. 구멍에서 잰 처음 화면의 거리이고 값표 양옆이다.
    private static readonly Vector2[] s_restOffsets =
    {
        new(2f, -1.35f), new(2.85f, -1.35f), new(1.6f, -0.85f), new(2.45f, -0.85f), new(-1.65f, -1.2f)
    };

    // 구역마다 나올 수 있는 가장 좋은 돈이다. 동전, 지폐, 돈다발, 금괴가 0부터 3까지다.
    private static readonly int[] s_richestLooks = { 0, 1, 2, 2, 3 };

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
    private readonly List<CoinView> _lying = new();
    private readonly Stack<CoinView> _idle = new();
    private HeistGame _game;
    private Vector2 _lastPointer;
    private bool _hasLastPointer;
    private bool _isHintPending;
    private float _keptRatio = 1f;
    private bool _isSweepRequested;
    // 엔진이 이미 쓸어 갔지만 아직 동전이 되지 않은 돈이다. 뒤늦게 온 동전에서 뺀다.
    private decimal _sweptAmount;

    // 달의 돈이 상자에 닿았다. 화면 가득 터지는 돈이라 바닥에 놓지 않고 모두 주운 것으로 한다.
    public event System.Action MoonPaid;

    // 처음 화면보다 몇 배 넓게 보고 있는지다. 화면에서의 크기와 거리를 지킬 때 곱한다.
    // 장물로 살짝 다가가는 화면은 넣지 않아, 누운 동전이 움직이지 않는다.
    public float ViewRatio => transform.lossyScale.x;

    // 동전이 눕는 땅의 왼쪽 끝이다.
    public float LeftEdge => _hole.position.x + ((_ground.xMin - _hole.position.x) * ViewRatio);

    public void Begin(HeistGame game, bool isNewRun)
    {
        _game = game;
        _isHintPending = isNewRun;
    }

    public void Launch(decimal amount, Vector2 from, bool isLucky)
    {
        amount = DropSwept(amount);

        if (amount > 0m)
        {
            CoinView coin = Rent();
            coin.IsLucky = isLucky;
            coin.Launch(amount, from, isLucky ? PickEmptiest(0f) : PickLanding());
        }
    }

    // 가방에서 쏟아진 돈 한 몫이다. 구멍을 거치지 않고 from에서 솟아 landing에 눕는다.
    public void Spill(decimal amount, Vector2 from, Vector2 landing, bool isBundle)
    {
        amount = DropSwept(amount);

        if (amount > 0m)
        {
            CoinView coin = isBundle ? CreateBundle(SpilledBundleSize) : Rent();
            coin.Spill(amount, from, landing, LootLockView.OpenDelaySeconds);
        }
    }

    // 다음 Follow에서 보이는 동전을 모두 구멍으로 쓸어 보낸다. 돈은 엔진이 이미 옮겼다.
    public void RequestSweep() => _isSweepRequested = true;

    // 통째로 든 장물의 값이다. 일부는 동전으로 튀고, 나머지는 다른 동전과 합치지 않는 돈다발 하나다.
    public void LaunchBundle(decimal amount, Vector2 from, float sizeRatio)
    {
        // 달이 들어가기 전에 떨어지던 장물의 돈은 달의 돈이 아니다.
        if (_game.IsFinished && amount == _game.FinalAmount)
        {
            _game.Collect(amount);
            MoonPaid?.Invoke();
            return;
        }

        amount = DropSwept(amount);

        if (amount <= 0m)
        {
            return;
        }

        int count = Mathf.RoundToInt(SplashCount * sizeRatio);
        decimal piece = decimal.Floor(amount * SplashShare / count * 100m) / 100m;
        CreateBundle(sizeRatio).Launch(amount - (piece * count), from, PickEmptiest(BundleMargin * sizeRatio));

        for (int i = 0; i < count && piece > 0m; i++)
        {
            Rent().Launch(piece, from, PickLanding());
        }
    }

    // 엔진과 개미가 이번 프레임을 마친 뒤 부른다. 아직 동전이 되지 않은 돈을 받아 바닥 돈과 견준다.
    public void Follow(float deltaSeconds, decimal arrivingAmount)
    {
        // 동전과 글자는 지하 묶음 아래라 크기는 저절로 화면에서 같고, 월드 거리만 비율을 곱한다.
        _hint.ViewRatio = ViewRatio;
        KeepScreenPlaces();
        AdvanceCoins(deltaSeconds);
        SweepAll(arrivingAmount);
        MatchGroundMoney(arrivingAmount - _sweptAmount);
        SweepPointer();
    }

    public Vector2 FindRestPoint(int index) => (Vector2)_hole.position + (s_restOffsets[index] * ViewRatio);

    public bool IsSamePile(Vector2 first, Vector2 second)
    {
        return Vector2.Distance(first, second) < HandDistance * 2f * ViewRatio;
    }

    public bool HasLyingNear(Vector2 point) => _lying.Exists(coin => IsInHand(coin, point));

    // 손 닿는 거리 안의 돈을 더해 가장 큰 곳이다. 맡을 곳이 없으면 null이다.
    public Vector2? FindRichestPoint(System.Predicate<Vector2> isTaken)
    {
        Vector2? richest = null;
        decimal richestAmount = 0m;

        foreach (CoinView coin in _lying)
        {
            decimal amount = isTaken(coin.Landing) ? 0m : SumNear(coin.Landing);

            if (amount > richestAmount)
            {
                richest = coin.Landing;
                richestAmount = amount;
            }
        }

        return richest;
    }

    // 수금개미가 손 닿는 돈을 쌓인 몫만큼 가방에 넣는다. 못 주운 값은 동전에 남긴다. 들어온 돈을 돌려준다.
    public decimal CollectNear(Vector2 point, Vector2 bag)
    {
        decimal total = 0m;

        for (int i = _lying.Count - 1; i >= 0; i--)
        {
            CoinView coin = _lying[i];

            if (!IsInHand(coin, point))
            {
                continue;
            }

            decimal collected = _game.CollectByCollector(coin.Amount);
            coin.Reduce(collected);
            total += collected;

            if (coin.Amount == 0m)
            {
                _lying.RemoveAt(i);
                coin.Leave(bag);
            }
        }

        return total * _game.Cards.Loadout.PickupMoneyRatio;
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

    // 이어 연 판의 바닥 돈처럼 화면에 없는 돈은 동전으로 놓는다.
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
    }

    private decimal DropSwept(decimal amount)
    {
        decimal swept = System.Math.Min(_sweptAmount, amount);
        _sweptAmount -= swept;

        return amount - swept;
    }

    private void SweepAll(decimal arrivingAmount)
    {
        _sweptAmount = System.Math.Min(_sweptAmount, arrivingAmount);

        // 끝난 판의 돈은 플레이어가 직접 줍는다.
        if (!_isSweepRequested || _game.IsFinished)
        {
            return;
        }

        _isSweepRequested = false;
        // 지금 바닥 돈은 엔진이 쓸고 난 뒤에 들어온 돈이라 쓸린 몫이 아니다.
        _sweptAmount = System.Math.Max(0m, arrivingAmount - _game.GroundMoney.Amount);
        _lying.Clear();

        foreach (CoinView coin in _coins)
        {
            if (coin.State is not (CoinState.Leaving or CoinState.Idle))
            {
                coin.Leave(_hole.position);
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
        for (int i = _lying.Count - 1; i >= 0; i--)
        {
            CoinView coin = _lying[i];

            if (CalculateDistance(coin.Landing, from, to) > coin.PickDistance * ViewRatio)
            {
                continue;
            }

            _lying.RemoveAt(i);
            decimal received = _game.Collect(coin.Amount) * _game.Cards.Loadout.PickupMoneyRatio;
            _amounts.Show(coin.Landing, received, coin.LabelSize);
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

    private bool IsInHand(CoinView coin, Vector2 point)
    {
        return Vector2.Distance(coin.Landing, point) <= HandDistance * ViewRatio;
    }

    private decimal SumNear(Vector2 point)
    {
        decimal amount = 0m;

        foreach (CoinView coin in _lying)
        {
            amount += IsInHand(coin, point) ? coin.Amount : 0m;
        }

        return amount;
    }

    private CoinView CreateBundle(float sizeRatio)
    {
        CoinView bundle = Instantiate(_bundlePrefab, transform);
        bundle.Begin(_hole);
        bundle.ViewRatio = ViewRatio;
        bundle.SizeRatio = sizeRatio;
        _coins.Add(bundle);

        return bundle;
    }

    private CoinView Rent()
    {
        if (!_idle.TryPop(out CoinView coin))
        {
            coin = Instantiate(_coinPrefab, transform);
            coin.Begin(_hole);
        }

        coin.ViewRatio = ViewRatio;
        coin.RichestLook = s_richestLooks[_game.StageIndex];
        coin.IsLucky = false;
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
