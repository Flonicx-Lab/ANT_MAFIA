using UnityEngine;

// 현금 가방의 자물쇠가 깨물릴수록 크게 튀다가, 다 부서지면 가방이 열려 돈을 쏟는 모습을 보여 준다.
public class LootLockView : MonoBehaviour
{
    public const float OpenDelaySeconds = 0.15f; // 자물쇠가 튕겨 나간 뒤 뚜껑이 열리기까지다

    private const int SpillCount = 14;
    private const int SpillBundles = 3; // 앞의 몇 몫은 지폐로 솟는다
    private const float SpillNear = 0.55f; // 처음 화면으로 잰, 가방에서 돈이 눕는 가장 가까운 거리와 먼 거리다
    private const float SpillFar = 1.05f;
    private const float SpillDepth = 0.45f; // 비스듬히 본 땅이라 앞뒤가 짧다
    private const float GoldenAngle = 137.5f; // 한쪽으로 몰리지 않게 어긋난다
    private const float LockGravity = 14f;
    private const float LockSpin = 720f;
    private const float LockBounce = 0.35f;
    private const float LockFriction = 3f;
    private const float LockStopSpeed = 0.4f;
    private const float JoltSeconds = 0.22f;
    private const float JoltDegrees = 7f;
    private const float JoltSpeed = 55f;
    private const float WeakestJolt = 0.1f; // 자물쇠가 멀쩡할 때와 부서지기 직전에 커지는 비율이다
    private const float StrongestJolt = 0.38f;
    private const float OpenSeconds = 1.6f; // 쏟아지는 돈이 땅에 닿을 때까지 열린 채로 둔다
    private const float FadeSeconds = 0.4f;
    private const float PopRatio = 0.14f;
    private const float PopSeconds = 0.28f;

    [SerializeField] private LootBiteView _loot;
    [SerializeField] private SpriteRenderer _lock; // 닫힌 그림에 그려진 자물쇠를 꼭 덮는다
    [SerializeField] private SpriteRenderer _closedArt;
    [SerializeField] private SpriteRenderer _openedArt; // 닫힌 그림과 크기, 자리가 같다
    [SerializeField] private SpriteRenderer _shadow;

    private Vector3 _lockScale;
    private int _wholePieces;
    private int _shownPieces;
    private float _joltSeconds;
    private float _openedSeconds;
    private bool _isOpened;
    private Vector2 _lockVelocity = new(2.1f, 3.4f); // 튕겨 나가는 빠르기다
    private float _lockGroundY;
    private bool _hasLockLanded;
    private GroundDustView _dust;

    private void Awake()
    {
        _openedArt.enabled = false;
        _lockScale = _lock.transform.localScale;
    }

    private void LateUpdate()
    {
        if (_isOpened)
        {
            FollowOpened(Time.deltaTime);
            return;
        }

        FollowBites(Time.deltaTime);
    }

    public void Begin(int wholePieces)
    {
        _wholePieces = wholePieces;
        _shownPieces = _loot.Loot.RemainingPieces;
    }

    // 놀이 화면이 이 장물을 놓은 뒤 부른다. 다 보여 주면 스스로 없어진다.
    public void BreakOpen(GroundDustView dust, CoinFieldView coins)
    {
        Spill(coins);
        _dust = dust;
        _isOpened = true;
        SoundPlayer.Instance.Play(SoundCue.LockOpen);
        _openedArt.sortingOrder = _closedArt.sortingOrder;
        _lock.transform.SetParent(transform.parent, true);
        _lock.transform.localRotation = Quaternion.identity;
        _lock.sortingOrder = _closedArt.sortingOrder + 2;
        _lockGroundY = transform.position.y - _lock.bounds.extents.y;
    }

    // 돈은 바로 넘겨 두고, 뚜껑이 열릴 때부터 보이게 한다.
    private void Spill(CoinFieldView coins)
    {
        decimal amount = _loot.Loot.PaidAmount;
        decimal share = System.Math.Floor(amount / SpillCount);
        Vector2 center = _loot.Center;

        for (int i = 0; i < SpillCount; i++)
        {
            float angle = i * GoldenAngle * Mathf.Deg2Rad;
            float distance = Mathf.Lerp(SpillNear, SpillFar, (i + 1f) / SpillCount) * coins.ViewRatio;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * SpillDepth);
            decimal part = i == 0 ? amount - (share * (SpillCount - 1)) : share;
            coins.Spill(part, center, (Vector2)transform.position + (direction * distance), i < SpillBundles);
        }
    }

    private void FollowBites(float deltaSeconds)
    {
        int remaining = _loot.Loot.RemainingPieces;

        if (remaining < _shownPieces)
        {
            _shownPieces = remaining;
            _joltSeconds = JoltSeconds;
            SoundPlayer.Instance.Play(SoundCue.Lock);
        }

        _joltSeconds = Mathf.Max(0f, _joltSeconds - deltaSeconds);
        float damage = 1f - ((float)remaining / _wholePieces);
        float jolt = _joltSeconds / JoltSeconds;
        float swing = Mathf.Sin(Time.time * JoltSpeed) * JoltDegrees * jolt;
        _lock.transform.localRotation = Quaternion.Euler(0f, 0f, swing);
        _lock.transform.localScale = _lockScale * (1f + (Mathf.Lerp(WeakestJolt, StrongestJolt, damage) * jolt));
        _lock.sortingOrder = _loot.ArtOrder + 1;
    }

    private void FollowOpened(float deltaSeconds)
    {
        _openedSeconds += deltaSeconds;
        TumbleLock(deltaSeconds);
        float openSeconds = _openedSeconds - OpenDelaySeconds;
        _openedArt.enabled = openSeconds >= 0f;
        _closedArt.enabled = openSeconds < 0f;
        float pop = Mathf.Sin(Mathf.Clamp01(openSeconds / PopSeconds) * Mathf.PI) * PopRatio;
        transform.localScale = new Vector3(1f - (pop * 0.5f), 1f + pop, 1f);
        float ratio = Mathf.Clamp01((OpenSeconds - _openedSeconds) / FadeSeconds);
        SetAlpha(_openedArt, ratio);
        SetAlpha(_lock, ratio);
        // 그림자는 원래 옅으므로 더 옅어질 때만 따라간다.
        SetAlpha(_shadow, Mathf.Min(_shadow.color.a, ratio));

        if (_openedSeconds >= OpenSeconds)
        {
            Destroy(_lock.gameObject);
            Destroy(gameObject);
        }
    }

    // 튕겨 나간 자물쇠가 땅에 부딪혀 먼지를 내고 굴러가다 멎는다.
    private void TumbleLock(float deltaSeconds)
    {
        _lockVelocity.y -= LockGravity * deltaSeconds;
        Vector2 position = (Vector2)_lock.transform.position + (_lockVelocity * deltaSeconds);

        if (position.y <= _lockGroundY)
        {
            position.y = _lockGroundY;
            _lockVelocity.y = -_lockVelocity.y * LockBounce;
            _lockVelocity.y = _lockVelocity.y < LockStopSpeed ? 0f : _lockVelocity.y;
            ShowLockLanding(position);
        }

        if (_hasLockLanded)
        {
            _lockVelocity.x = Mathf.MoveTowards(_lockVelocity.x, 0f, LockFriction * deltaSeconds);
        }

        _lock.transform.position = position;
        float speedRatio = _lockVelocity.x / LockFriction;
        _lock.transform.Rotate(0f, 0f, -LockSpin * speedRatio * deltaSeconds);
    }

    private void ShowLockLanding(Vector2 position)
    {
        if (!_hasLockLanded)
        {
            _hasLockLanded = true;
            _dust.Show(position + (Vector2.down * _lock.bounds.extents.y), _lock.bounds.size.x);
        }
    }

    private static void SetAlpha(SpriteRenderer target, float alpha)
    {
        Color color = target.color;
        color.a = alpha;
        target.color = color;
    }
}
