using System;
using System.Collections.Generic;

// 새 엔진의 한 판에서 돈, 구역, 장물을 바꾸는 유일한 창구다.
public class HeistGame
{
    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly LootTable _table;
    private readonly AntCrew _crew;
    private double _placeWaitSeconds;

    public Money Balance { get; private set; }

    // 구멍에 들어갔지만 아직 줍지 않은 돈이다.
    public Money GroundMoney { get; private set; }
    public int StageIndex { get; private set; }
    public LootKind UnlockedLoot { get; private set; }
    public LootKind? ErrandLoot { get; private set; }
    public bool IsFinished { get; private set; }
    public CrewLevels Levels { get; }
    public BlackMarket Market { get; }
    public IReadOnlyList<Loot> Loots => _table.Loots;
    public IReadOnlyList<ColonyAnt> Ants => _crew.Ants;
    public int FreeCells => Stage.Cells - _table.UsedCells;

    // 줍는 속도의 기준으로, 지구를 뺀 가장 뒤쪽 장물의 한 입 값이다.
    public decimal ReferenceAmount
    {
        get
        {
            int lootIndex = Math.Min((int)UnlockedLoot, (int)LootKind.Car);

            return _prices.Loots[lootIndex].PiecePrice * (1 + Levels.GetCount(HeistPurchase.Mouth));
        }
    }

    private StageSpec Stage => _prices.Stages[StageIndex];

    private bool IsEarthPending => UnlockedLoot == LootKind.Earth && _table.Find(LootKind.Earth) == null;

    public HeistGame(HeistPriceTable prices, Random random)
    {
        _prices = prices;
        Levels = new CrewLevels(prices.Purchases);
        Market = new BlackMarket(prices.ShopItems, random);
        _stats = new CrewStats(prices.Tuning, Levels, Market, random);
        _table = new LootTable(prices.Loots);
        _crew = new AntCrew(prices, _stats, _table);
        Balance = new Money(0m);
        GroundMoney = new Money(0m);
        _table.Place(LootKind.Sugar);

        for (int i = 0; i < prices.Tuning.StartingWorkerCount; i++)
        {
            _crew.Add(ColonyAntKind.Worker, Stage);
        }
    }

    public void Advance(double seconds)
    {
        if (IsFinished || seconds <= 0d)
        {
            return;
        }

        AdvancePlaceWait(seconds);
        PlaceEarth();
        RunErrand();
        GroundMoney = GroundMoney.Add(new Money(_crew.Advance(seconds, Stage)));
        AdvanceLoots(seconds);
        RunCollectors(seconds);
    }

    // 개미가 아직 없는 화면은 Advance 대신 놓는 간격만 흘려 장물이 줄지 않게 한다.
    public void AdvancePlaceWait(double seconds) => _placeWaitSeconds -= seconds;

    public HeistFailure ExpandStage()
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (StageIndex == _prices.Stages.Count - 1)
        {
            return HeistFailure.MaxReached;
        }

        HeistFailure failure = Pay(new Money(_prices.Stages[StageIndex + 1].ExpandCost));

        if (failure == HeistFailure.None)
        {
            StageIndex++;
        }

        return failure;
    }

    public HeistFailure UnlockNextLoot()
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (UnlockedLoot == LootKind.Earth)
        {
            return HeistFailure.MaxReached;
        }

        if ((int)UnlockedLoot >= StageIndex)
        {
            return HeistFailure.NotUnlocked;
        }

        HeistFailure failure = Pay(new Money(_prices.Loots[(int)UnlockedLoot + 1].OpenCost));

        if (failure == HeistFailure.None)
        {
            UnlockedLoot++;
            PlaceEarth();
        }

        return failure;
    }

    public bool CanPay(Money cost) => !IsFinished && Balance.CanAfford(cost);

    public bool HasRoom(LootKind kind) => !IsEarthPending && _prices.Loots[(int)kind].Cells <= FreeCells;

    // 지구는 열면 저절로 놓이므로 여기서 놓지 않는다. 지구가 칸을 기다리는 동안은 다른 장물도 받지 않는다.
    public HeistFailure PlaceLoot(LootKind kind)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (kind > UnlockedLoot || kind == LootKind.Earth)
        {
            return HeistFailure.NotUnlocked;
        }

        if (_placeWaitSeconds > 0d)
        {
            return HeistFailure.PlacingTooSoon;
        }

        if (!HasRoom(kind))
        {
            return HeistFailure.NotEnoughSpace;
        }

        HeistFailure failure = Pay(new Money(_prices.Loots[(int)kind].PlaceCost));

        if (failure == HeistFailure.None)
        {
            _table.Place(kind);
            _placeWaitSeconds = _prices.Tuning.PlaceIntervalSeconds;
        }

        return failure;
    }

    public HeistFailure Buy(HeistPurchase purchase)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        HeistFailure failure = Levels.CheckOffer(purchase, StageIndex);

        if (failure == HeistFailure.None)
        {
            failure = Pay(Levels.GetCost(purchase));
        }

        if (failure != HeistFailure.None)
        {
            return failure;
        }

        Levels.Add(purchase);
        AddAnt(purchase);

        return HeistFailure.None;
    }

    public HeistFailure BuyShopItem(ShopCategory category)
    {
        if (IsFinished)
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

    // null이면 심부름꾼이 아무것도 놓지 않는다.
    public void SelectErrandLoot(LootKind? kind) => ErrandLoot = kind;

    public bool CanLift(Loot loot)
    {
        return !loot.IsBeingLifted && loot.RemainingPieces > 0
            && loot.RemainingPieces <= _crew.CalculateFreeStrength();
    }

    public HeistFailure Rally(Loot loot)
    {
        return loot.Kind == LootKind.Earth ? HeistFailure.NotLiftable : StartLift(loot);
    }

    public HeistFailure LiftEarth()
    {
        Loot earth = _table.Find(LootKind.Earth);

        return earth == null ? HeistFailure.NotLiftable : StartLift(earth);
    }

    // 바닥에 있는 만큼만 잔액으로 옮기고 옮긴 값을 돌려준다.
    public decimal Collect(decimal amount)
    {
        if (IsFinished)
        {
            return 0m;
        }

        Money collected = new(Math.Min(amount, GroundMoney.Amount));
        GroundMoney = GroundMoney.Subtract(collected);
        Balance = Balance.Add(collected);

        return collected.Amount;
    }

    private HeistFailure Pay(Money cost)
    {
        if (!Balance.CanAfford(cost))
        {
            return HeistFailure.NotEnoughMoney;
        }

        Balance = Balance.Subtract(cost);

        return HeistFailure.None;
    }

    private void AddAnt(HeistPurchase purchase)
    {
        switch (purchase)
        {
            case HeistPurchase.Worker:
                _crew.Add(ColonyAntKind.Worker, Stage);
                break;
            case HeistPurchase.Soldier:
                _crew.Add(ColonyAntKind.Soldier, Stage);
                break;
            case HeistPurchase.Winged:
                _crew.Add(ColonyAntKind.Winged, Stage);
                break;
        }
    }

    private HeistFailure StartLift(Loot loot)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (!CanLift(loot))
        {
            return HeistFailure.NotLiftable;
        }

        double liftSeconds = _stats.CalculateLiftSeconds(Stage);
        loot.StartLift(liftSeconds);
        _crew.Rally(loot, liftSeconds);

        return HeistFailure.None;
    }

    private void PlaceEarth()
    {
        if (IsEarthPending && _prices.Loots[(int)LootKind.Earth].Cells <= FreeCells)
        {
            _table.Place(LootKind.Earth);
        }
    }

    private void RunErrand()
    {
        if (ErrandLoot.HasValue && Levels.GetCount(HeistPurchase.Errand) > 0)
        {
            PlaceLoot(ErrandLoot.Value);
        }
    }

    private void AdvanceLoots(double seconds)
    {
        foreach (Loot loot in _table.Loots)
        {
            if (loot.IsBeingLifted)
            {
                FinishLift(loot, seconds);
                continue;
            }

            loot.AdvanceLiftable(CanLift(loot), seconds);
            RunBoss(loot);
        }

        foreach (Loot loot in _table.Loots)
        {
            if (loot.RemainingPieces == 0)
            {
                _crew.Release(loot);
            }
        }

        _table.RemoveEmpty();
    }

    // 통째로 든 값은 구멍에 들어가는 순간 바로 잔액이 된다.
    private void FinishLift(Loot loot, double seconds)
    {
        int pieces = loot.AdvanceLift(seconds);

        if (pieces == 0)
        {
            return;
        }

        Balance = Balance.Add(new Money(pieces * _prices.Loots[(int)loot.Kind].PiecePrice));
        IsFinished |= loot.Kind == LootKind.Earth;
    }

    private void RunBoss(Loot loot)
    {
        bool isBossReady = Levels.GetCount(HeistPurchase.Boss) > 0
            && loot.LiftableSeconds >= _prices.Tuning.BossDelaySeconds;

        if (isBossReady)
        {
            Rally(loot);
        }
    }

    private void RunCollectors(double seconds)
    {
        int collectorCount = Levels.GetCount(HeistPurchase.Collector);
        decimal perSecond = _prices.Tuning.CollectorPiecesPerSecond * collectorCount * ReferenceAmount;

        Collect(perSecond * (decimal)seconds);
    }
}
