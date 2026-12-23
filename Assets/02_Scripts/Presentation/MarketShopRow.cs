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

    private HeistGame _game;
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

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _meter = new EffectMeter(game, prices);
    }

    public void Refresh()
    {
        ShopItem? item = _game.Market.FindOffer(_category);

        if (item == null)
        {
            _row.SetIcon(null);
            _row.Show(CreateEmptyContent());
            return;
        }

        MarketOffer offer = Array.Find(_offers, candidate => candidate.Item == item);
        Money cost = _game.Market.GetCost(_category);
        bool isAffordable = _game.CanPay(cost);
        string effect = EffectGuide.Describe(offer.Item, _meter, _prices.Tuning);

        _row.SetIcon(offer.Icon);
        _row.Show(new ShopRowContent
        {
            Name = offer.Name,
            Detail = effect ?? offer.Description,
            Tip = effect == null ? null : offer.Description, // 줄에 이미 적은 말은 되풀이하지 않는다
            Cost = cost.Amount,
            CountText = DescribeCount(offer.Item),
            IsAffordable = isAffordable,
            IsAvailable = isAffordable
        });
    }

    private void OnButtonPressed()
    {
        _game.BuyShopItem(_category);
    }

    private string DescribeCount(ShopItem item)
    {
        int maxCount = _prices.ShopItems.First(spec => spec.Item == item).MaxCount;

        return maxCount > 1 ? $"{_game.Market.GetCount(item)}/{maxCount}" : "1회";
    }

    private ShopRowContent CreateEmptyContent()
    {
        int? stageIndex = _game.Market.FindNextStageIndex(_category);

        return new ShopRowContent
        {
            Notice = stageIndex.HasValue ? ShopRowContent.DescribeStageLock(stageIndex.Value) : "품절",
            IsLocked = stageIndex.HasValue
        };
    }
}
