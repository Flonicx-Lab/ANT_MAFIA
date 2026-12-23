// 강화와 암시장 물건을 팔고, 부하와 간부를 들인다.
public class ShopManager
{
    private readonly Turf _turf;
    private readonly HeistPurse _purse;
    private readonly AntCrew _crew;
    private readonly LootTable _table;
    private readonly LootLocks _locks;
    private readonly ErrandDesk _errand;
    private readonly HeistEnding _ending;

    public CrewLevels Levels { get; }
    public BlackMarket Market { get; }
    public HenchmanCrew Henchmen { get; }
    public CapoRanks Capos { get; }

    public ShopManager(CrewLevels levels, BlackMarket market, HenchmanCrew henchmen, CapoRanks capos, Turf turf,
        HeistPurse purse, AntCrew crew, LootTable table, LootLocks locks, ErrandDesk errand, HeistEnding ending)
    {
        Levels = levels;
        Market = market;
        Henchmen = henchmen;
        Capos = capos;
        _turf = turf;
        _purse = purse;
        _crew = crew;
        _table = table;
        _locks = locks;
        _errand = errand;
        _ending = ending;
    }

    // 달이 구멍에 걸리면 더 벌 길이 없다. 넓힐 돈이 모자라면 있는 돈만 받아 판이 막히지 않게 한다.
    public Money GetCost(HeistPurchase purchase)
    {
        Money cost = Levels.GetCost(purchase);
        bool isLastResort = purchase == HeistPurchase.HoleWidth && !_purse.Balance.CanAfford(cost)
            && _table.Find(LootKind.Moon) is { IsJammed: true };

        return isLastResort ? _purse.Balance : cost;
    }

    public HeistFailure Buy(HeistPurchase purchase)
    {
        if (_ending.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        HeistFailure failure = Levels.CheckOffer(purchase, _turf.StageIndex);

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
        if (_ending.IsFinished)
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
        return _ending.IsFinished ? HeistFailure.RunFinished : Henchmen.Buy(henchman, _purse);
    }

    public HeistFailure PromoteCapo() => _ending.IsFinished ? HeistFailure.RunFinished : Capos.Promote();

    private HeistFailure Pay(Money cost)
    {
        return _purse.TryPay(cost) ? HeistFailure.None : HeistFailure.NotEnoughMoney;
    }

    private void ApplyPurchase(HeistPurchase purchase)
    {
        switch (purchase)
        {
            case HeistPurchase.Worker:
                _crew.Add(ColonyAntKind.Worker, _turf.Current);
                break;
            case HeistPurchase.Soldier:
                _crew.Add(ColonyAntKind.Soldier, _turf.Current);
                break;
            case HeistPurchase.Winged:
                _crew.Add(ColonyAntKind.Winged, _turf.Current);
                break;
            case HeistPurchase.Errand:
                // 단계를 올릴 때는 유저가 골라 둔 장물을 바꾸지 않는다.
                if (Levels.GetCount(HeistPurchase.Errand) == 1)
                {
                    _errand.SelectNewest(_locks.Unlocked);
                }

                break;
        }
    }
}
