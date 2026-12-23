using System;
using System.Linq;
using UnityEngine;

// 암시장의 한 칸에 지금 나온 물건을 사는 상점 줄이다.
public class MarketShopRow : MonoBehaviour
{
    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;
    [SerializeField] private ShopCategory _category;
    [SerializeField] private MarketOffer[] _offers;

    private HeistManager _heist;
    private HeistPriceTable _prices;
    private EffectMeter _meter;

    private void OnEnable()
    {
        _button.Pressed += OnButtonPressed;
    }

    private void OnDisable()
    {
        _button.Pressed -= OnButtonPressed;
    }

    public void Begin(HeistManager heist, HeistPriceTable prices)
    {
        _heist = heist;
        _prices = prices;
        _meter = new EffectMeter(heist, prices);
    }

    public void Refresh()
    {
        ShopItem? item = _heist.Market.FindOffer(_category);

        if (item == null)
        {
            _row.SetIcon(null);
            _row.Show(CreateEmptyContent());
            return;
        }

        MarketOffer offer = Array.Find(_offers, candidate => candidate.Item == item);
        Money cost = _heist.Market.GetCost(_category);
        bool isAffordable = _heist.CanPay(cost);

        _row.SetIcon(offer.Icon);
        _row.Show(new ShopRowContent
        {
            Name = offer.Name,
            Detail = offer.Description,
            Tip = EffectGuide.Describe(offer.Item, _meter, _prices.Tuning),
            Cost = cost.Amount,
            CountText = DescribeCount(offer.Item),
            IsAffordable = isAffordable,
            IsAvailable = isAffordable
        });
    }

    private void OnButtonPressed()
    {
        SoundPlayer.Instance.PlayPurchase(_heist.BuyShopItem(_category));
    }

    private string DescribeCount(ShopItem item)
    {
        int maxCount = _prices.ShopItems.First(spec => spec.Item == item).MaxCount;

        return maxCount > 1 ? $"{_heist.Market.GetCount(item)}/{maxCount}" : "1회 한정";
    }

    private ShopRowContent CreateEmptyContent()
    {
        int? stageIndex = _heist.Market.FindNextStageIndex(_category);

        return new ShopRowContent
        {
            Notice = stageIndex.HasValue ? ShopRowContent.DescribeStageLock(stageIndex.Value) : "품절",
            IsLocked = stageIndex.HasValue
        };
    }
}
