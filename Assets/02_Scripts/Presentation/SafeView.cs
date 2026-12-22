using UnityEngine;

// 보유 돈이 다음 목표 값에 얼마나 찼는지 금고 속 동전으로 보여 주고, 다 차면 금빛으로 빛낸다.
public class SafeView : MonoBehaviour
{
    private const float CoinSeconds = 0.05f; // 동전 하나가 놓이거나 빠지는 시간이다
    private const float GlowSeconds = 1.6f;
    private const float GlowMinAlpha = 0.45f;
    private const float GlowMaxAlpha = 0.95f;

    [SerializeField] private SpriteRenderer[] _coins; // 아래부터 차오르는 순서다
    [SerializeField] private SpriteRenderer _glow;

    private HeistGame _game;
    private HeistPriceTable _prices;
    private int _shownCount;
    private float _coinWait;

    // 달을 연 뒤에는 살 것이 없다.
    private bool HasGoal => _game.UnlockedLoot != LootKind.Moon;

    private bool HasReachedGoal => _game.Balance.CanAfford(new Money(GoalCost));

    // 마지막 구역에서는 달을 여는 값이 목표다.
    private decimal GoalCost
    {
        get
        {
            int next = _game.StageIndex + 1;

            return next < _prices.Stages.Count
                ? _prices.Stages[next].ExpandCost
                : _prices.Loots[(int)LootKind.Moon].OpenCost;
        }
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _shownCount = CountCoins();
        Show();
    }

    public void Follow(float deltaSeconds)
    {
        _coinWait -= deltaSeconds;
        int goal = CountCoins();

        if (_shownCount != goal && _coinWait <= 0f)
        {
            _shownCount += goal > _shownCount ? 1 : -1;
            _coinWait = CoinSeconds;
        }

        Show();
    }

    // 모자라는 동안에는 마지막 동전을 남겨 다 찬 것과 구별한다.
    private int CountCoins()
    {
        if (!HasGoal || HasReachedGoal)
        {
            return _coins.Length;
        }

        int count = (int)decimal.Ceiling(_game.Balance.Amount / GoalCost * _coins.Length);

        return Mathf.Min(count, _coins.Length - 1);
    }

    private void Show()
    {
        for (int i = 0; i < _coins.Length; i++)
        {
            _coins[i].enabled = i < _shownCount;
        }

        _glow.enabled = HasGoal && HasReachedGoal && _shownCount == _coins.Length;
        float pulse = (Mathf.Sin(Time.time * Mathf.PI * 2f / GlowSeconds) + 1f) * 0.5f;
        Color color = _glow.color;
        color.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha, pulse);
        _glow.color = color;
    }
}
