using UnityEngine;

// 개미나 강화 하나를 사는 상점 줄이다.
public class CrewShopRow : MonoBehaviour
{
    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;
    [SerializeField] private HeistPurchase _purchase;
    [SerializeField] private string _name; // 개미 줄의 이름과 설명은 AntGuide가 정하므로 비워 둔다
    [SerializeField] private string _tip;

    private HeistGame _game;
    private PurchaseSpec _spec;
    private HeistTuning _tuning;
    private EffectMeter _meter;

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
        _meter = new EffectMeter(game, prices);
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

        int count = _game.Levels.GetCappedCount(_purchase);
        ShopRowContent content = new()
        {
            Name = AntGuide.FindName(_purchase) ?? _name,
            Detail = EffectGuide.Describe(_purchase, _meter, offer == HeistFailure.MaxReached),
            Tip = DescribeTip(),
            CountText = $"{count}/{_spec.MaxCount}"
        };

        if (offer == HeistFailure.MaxReached)
        {
            content.PriceText = "최대";
            return content;
        }

        Money cost = _game.Levels.GetCost(_purchase);
        content.Cost = cost.Amount;
        content.IsAffordable = _game.CanPay(cost);
        content.IsAvailable = content.IsAffordable;

        return content;
    }

    private string DescribeTip()
    {
        string job = AntGuide.DescribeJob(_purchase, _tuning);

        if (job == null)
        {
            return _tip;
        }

        string benefit = AntGuide.DescribeBenefit(_purchase);

        return benefit == null ? job : $"{job}\n{benefit}";
    }
}
