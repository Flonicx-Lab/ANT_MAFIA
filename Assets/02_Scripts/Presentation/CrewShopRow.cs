using System.Linq;
using UnityEngine;

// 개미나 강화 하나를 사는 상점 줄이다.
public class CrewShopRow : MonoBehaviour
{
    private const double PercentScale = 100d;

    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;
    [SerializeField] private HeistPurchase _purchase;
    [SerializeField] private string _name; // 개미 줄의 이름과 설명은 AntGuide가 정하므로 비워 둔다
    [SerializeField] private string _tip;
    [SerializeField] private string _valueLabel; // 값 앞에 한 번만 붙는 말이다

    private HeistGame _game;
    private PurchaseSpec _spec;
    private HeistTuning _tuning;

    private void OnEnable()
    {
        _button.Pressed += OnButtonPressed;
    }

    private void OnDisable()
    {
        _button.Pressed -= OnButtonPressed;
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _spec = prices.Purchases[_purchase];
        _tuning = prices.Tuning;
    }

    public void Refresh()
    {
        _row.Show(CreateContent());
    }

    private void OnButtonPressed()
    {
        _game.Buy(_purchase);
    }

    private ShopRowContent CreateContent()
    {
        HeistFailure offer = _game.Levels.CheckOffer(_purchase, _game.StageIndex);

        if (offer == HeistFailure.NotUnlocked)
        {
            return new ShopRowContent
            {
                Notice = ShopRowContent.DescribeStageLock(_spec.StageIndex),
                IsLocked = true
            };
        }

        int count = _game.Levels.GetCount(_purchase);
        ShopRowContent content = new()
        {
            Name = AntGuide.FindName(_purchase) ?? _name,
            Detail = $"{_valueLabel}{DescribeValue(count)}",
            Tip = DescribeTip(),
            CountText = $"{count}/{_spec.MaxCount}"
        };

        if (offer == HeistFailure.MaxReached)
        {
            content.PriceText = "다 샀다";
            return content;
        }

        Money cost = _game.Levels.GetCost(_purchase);
        content.Detail += $" → {DescribeValue(count + 1)}";
        content.Cost = cost.Amount;
        content.IsAffordable = _game.CanPay(cost);
        content.IsAvailable = content.IsAffordable;

        return content;
    }

    // 구역을 빼앗다 잃거나 간부로 합친 개미는 산 횟수에 남아 있으므로 살아 있는 수를 센다.
    private int CountWorkers() => _game.Ants.Count(ant => ant.Kind == ColonyAntKind.Worker && !ant.IsCapo);

    private string DescribeTip()
    {
        string job = AntGuide.DescribeJob(_purchase, _tuning);

        return job == null ? _tip : $"{job}\n{AntGuide.DescribeRemedy(_purchase)}";
    }

    private string DescribeValue(int count)
    {
        return _purchase switch
        {
            HeistPurchase.Worker => $"{CountWorkers() + count - _game.Levels.GetCount(_purchase)}마리",
            HeistPurchase.Jaw => $"{1d + (_tuning.JawSpeedPerLevel * count):0.##}배",
            HeistPurchase.Walk => $"{1d + (_tuning.WalkSpeedPerLevel * count):0.##}배",
            HeistPurchase.Mouth => $"{1 + count}조각",
            HeistPurchase.Crit => $"{_tuning.CritChancePerLevel * count * PercentScale:0.##}%",
            _ => $"{count}마리"
        };
    }
}
