// 강화와 암시장 물건을 팔고, 부하와 간부를 들인다.
public class ShopManager
{
    private readonly HeistWorld _world;

    public CrewLevels Levels => _world.Levels;
    public BlackMarket Market => _world.Market;
    public HenchmanCrew Henchmen => _world.Henchmen;
    public CapoRanks Capos => _world.Capos;

    public ShopManager(HeistWorld world)
    {
        _world = world;
    }

    public Money GetCost(HeistPurchase purchase) => _world.GetCost(purchase);

    public HeistFailure Buy(HeistPurchase purchase)
    {
        if (_world.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        HeistFailure failure = Levels.CheckOffer(purchase, _world.Turf.StageIndex);

        if (failure == HeistFailure.None)
        {
            failure = Pay(GetCost(purchase));
        }

        if (failure != HeistFailure.None)
        {
            return failure;
        }

        Levels.Add(purchase);
        ApplyPurchase(purchase);

        return HeistFailure.None;
    }

    public HeistFailure BuyShopItem(ShopCategory category)
    {
        if (_world.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (Market.FindOffer(category) == null)
        {
            return HeistFailure.NotOffered;
        }

        HeistFailure failure = Pay(Market.GetCost(category));

        if (failure == HeistFailure.None)
        {
            Market.Take(category);
        }

        return failure;
    }

    public HeistFailure Hire(Henchman henchman)
    {
        return _world.IsFinished ? HeistFailure.RunFinished : Henchmen.Buy(henchman, _world.Purse);
    }

    public HeistFailure PromoteCapo() => _world.IsFinished ? HeistFailure.RunFinished : Capos.Promote();

    private HeistFailure Pay(Money cost)
    {
        return _world.Purse.TryPay(cost) ? HeistFailure.None : HeistFailure.NotEnoughMoney;
    }

    private void ApplyPurchase(HeistPurchase purchase)
    {
        switch (purchase)
        {
            case HeistPurchase.Worker:
                _world.Crew.Add(ColonyAntKind.Worker, _world.Turf.Current);
                break;
            case HeistPurchase.Soldier:
                _world.Crew.Add(ColonyAntKind.Soldier, _world.Turf.Current);
                break;
            case HeistPurchase.Winged:
                _world.Crew.Add(ColonyAntKind.Winged, _world.Turf.Current);
                break;
            case HeistPurchase.Errand:
                // 단계를 올릴 때는 유저가 골라 둔 장물을 바꾸지 않는다.
                if (Levels.GetCount(HeistPurchase.Errand) == 1)
                {
                    _world.Errand.SelectNewest(_world.Locks.Unlocked);
                }

                break;
        }
    }
}
