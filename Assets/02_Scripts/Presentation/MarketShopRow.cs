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
    }

    public void Refresh()
    {
        ShopItem? item = _game.Market.FindOffer(_category);

        if (item == null)
        {
            _row.SetIcon(null);
            _row.Show(new ShopRowContent { Notice = "다 팔렸다" });
            return;
        }

        MarketOffer offer = Array.Find(_offers, candidate => candidate.Item == item);
        Money cost = _game.Market.GetCost(_category);
        bool isAffordable = _game.CanPay(cost);

        _row.SetIcon(offer.Icon);
        _row.Show(new ShopRowContent
        {
            Name = offer.Name,
            Detail = offer.Description,
            Tip = offer.Description,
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
        if (_category == ShopCategory.Equipment)
        {
            return DescribeWearer();
        }

        int maxCount = _prices.ShopItems.First(spec => spec.Item == item).MaxCount;

        return maxCount > 1 ? $"{_game.Market.GetCount(item)}/{maxCount}" : "한 번";
    }

    private string DescribeWearer()
    {
        return _game.Market.FindUnequippedKind() switch
        {
            ColonyAntKind.Worker => AntGuide.FindName(HeistPurchase.Worker),
            ColonyAntKind.Soldier => AntGuide.FindName(HeistPurchase.Soldier),
            ColonyAntKind.Winged => AntGuide.FindName(HeistPurchase.Winged),
            _ => null
        };
    }
}
