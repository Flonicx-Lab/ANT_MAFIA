using System;
using System.Collections.Generic;

// 새 엔진의 한 판에서 돈, 구역, 장물을 바꾸는 유일한 창구다.
public class HeistGame
{
    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly LootTable _table;
    private readonly AntCrew _crew;
    private readonly CollectorAllowance _allowance = new();
    private readonly HeistPurse _purse = new();
    private readonly GoldenOrder _goldenOrder;
    private double _placeWaitSeconds;

    public Money Balance => _purse.Balance;
    public Money GroundMoney => _purse.GroundMoney;
    public Money Debt => _purse.Debt;
    public int StageIndex { get; private set; }
    public LootKind UnlockedLoot { get; private set; }
    public LootKind? ErrandLoot { get; private set; }
    public bool IsFinished { get; private set; }
    public CrewLevels Levels { get; }
    public BlackMarket Market { get; }
    public IReadOnlyList<Loot> Loots => _table.Loots;
    public IReadOnlyList<ColonyAnt> Ants => _crew.Ants;
    public IReadOnlyList<ColonyAnt> HoleQueue => _crew.HoleQueue;
    public IReadOnlyList<SlideCargo> SlideCargos => _crew.SlideCargos;
    public double HoneyPotShare => _stats.CalculateHoneyPotShare(IsHoleBlocked);

    // 통째로 든 장물이 첫 구멍을 지나는 중이다.
    public bool IsHoleBlocked => _crew.IsHoleBlocked;

    public decimal CollectorAllowance => _allowance.Amount;
    public int FreeCells => Stage.Cells - _table.UsedCells;

    // 줍는 속도의 기준으로, 달을 뺀 가장 뒤쪽 장물의 한 입 값이다.
    public decimal ReferenceAmount
    {
        get
        {
            int lootIndex = Math.Min((int)UnlockedLoot, (int)LootKind.Car);

            return _prices.Loots[lootIndex].PiecePrice * (1 + Levels.GetCount(HeistPurchase.Mouth));
        }
    }

    private StageSpec Stage => _prices.Stages[StageIndex];

    private bool IsMoonPending => UnlockedLoot == LootKind.Moon && _table.Find(LootKind.Moon) == null;

    public HeistGame(HeistPriceTable prices, Random random)
    {
        _prices = prices;
        Levels = new CrewLevels(prices.Purchases);
        Market = new BlackMarket(prices.ShopItems, random);
        _stats = new CrewStats(prices, Levels, Market, random);
        _table = new LootTable(prices.Loots);
        _crew = new AntCrew(prices, _stats, _table);
        _goldenOrder = new GoldenOrder(prices.Tuning.TheftsToGold);
        _table.Place(LootKind.Sugar);

        for (int i = 0; i < prices.Tuning.StartingWorkerCount; i++)
        {
            _crew.Add(ColonyAntKind.Worker, Stage);
        }
    }

    // 저장한 판을 되살린다. 개미가 물고 있던 짐과 미끄럼틀 위의 짐은 이미 바닥 돈에 들어 있고, 들던 장물은 내려놓은 상태가 된다.
    public static HeistGame Restore(HeistPriceTable prices, Random random, HeistSnapshot snapshot)
    {
        HeistGame game = new(prices, random);
        game.Apply(snapshot);

        return game;
    }

    // 물고 있는 짐과 미끄럼틀 위의 짐은 바닥 돈에 더해 담고, 이 판의 바닥 돈은 바꾸지 않는다.
    public HeistSnapshot CreateSnapshot()
    {
        List<HeistAntSnapshot> ants = new();
        List<HeistLootSnapshot> loots = new();
        Money groundMoney = GroundMoney;

        foreach (ColonyAnt ant in _crew.Ants)
        {
            ants.Add(ant.CreateSnapshot());
            groundMoney = groundMoney.Add(new Money(ant.CargoAmount));
        }

        foreach (Loot loot in _table.Loots)
        {
            loots.Add(loot.CreateSnapshot());
        }

        foreach (SlideCargo cargo in _crew.SlideCargos)
        {
            groundMoney = groundMoney.Add(new Money(cargo.Amount));
        }

        return new HeistSnapshot
        {
            StageIndex = StageIndex,
            Balance = Balance,
            GroundMoney = groundMoney,
            Debt = Debt,
            UnlockedLoot = UnlockedLoot,
            ErrandLoot = ErrandLoot,
            IsFinished = IsFinished,
            CountsByPurchase = Levels.CopyCounts(),
            Ants = ants,
            Loots = loots,
            CountsByItem = Market.CopyCounts(),
            EquipmentByKind = new Dictionary<ColonyAntKind, ShopItem>(Market.EquipmentByKind),
            TheftsByLoot = new Dictionary<LootKind, int>(_goldenOrder.TheftsByLoot),
            RuleOffer = Market.FindOffer(ShopCategory.Rule)
        };
    }

    public void Advance(double seconds)
    {
        if (IsFinished || seconds <= 0d)
        {
            return;
        }

        _placeWaitSeconds -= seconds;
        PlaceMoon();
        RunErrand();
        _purse.DropToGround(new Money(_crew.Advance(seconds, Stage)));
        AdvanceLoots(seconds);
        _allowance.Accrue(_stats.CalculateCollectRate(ReferenceAmount), seconds);
    }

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

        if (UnlockedLoot == LootKind.Moon)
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
            PlaceMoon();
        }

        return failure;
    }

    // 화면이 오는 개미를 미리 보낼 때도 엔진과 같은 순서로 고른다.
    public Loot FindBiteTarget(ColonyAntKind antKind, Predicate<Loot> hasRoom) => _table.FindBiteTarget(antKind, hasRoom);

    public bool IsSlideLoot(Loot loot) => _stats.IsSlideLoot(loot);

    public decimal GetPiecePrice(Loot loot) => _stats.CalculatePiecePrice(loot, _prices.Loots[(int)loot.Kind]);

    public bool CanPay(Money cost) => !IsFinished && Balance.CanAfford(cost);

    public bool HasRoom(LootKind kind) => !IsMoonPending && _prices.Loots[(int)kind].Cells <= FreeCells;

    // 돈이 모자랄 때 외상으로 하나 놓을 수 있다. 갚기 전에는 또 놓지 못한다.
    public bool CanPlaceOnCredit(LootKind kind)
    {
        return !IsFinished && Market.GetCount(ShopItem.Ledger) > 0 && !_purse.HasDebt
            && !Balance.CanAfford(new Money(_prices.Loots[(int)kind].PlaceCost));
    }

    // 달은 열면 저절로 놓이므로 여기서 놓지 않는다. 달이 칸을 기다리는 동안은 다른 장물도 받지 않는다.
    public HeistFailure PlaceLoot(LootKind kind) => Place(kind, CanPlaceOnCredit(kind));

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

    // 그 유형이 찬 장비를 다음 유형으로 옮긴다. 값은 없다.
    public HeistFailure MoveEquipment(ColonyAntKind from)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        return Market.TryMoveEquipment(from) ? HeistFailure.None : HeistFailure.NotEquipped;
    }

    // null이면 심부름꾼이 아무것도 놓지 않는다.
    public void SelectErrandLoot(LootKind? kind) => ErrandLoot = kind;

    public bool CanLift(Loot loot)
    {
        return !loot.IsBeingLifted && loot.RemainingPieces > 0
            && loot.RemainingPieces <= _crew.CalculateFreeStrength();
    }

    // 지정하면 들 수 있게 되는 순간 들고, 다시 부르면 지정을 거둔다. 이미 들 수 있으면 바로 든다.
    public HeistFailure ToggleMark(Loot loot)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (loot.Kind == LootKind.Moon || loot.IsBeingLifted || loot.RemainingPieces == 0)
        {
            return HeistFailure.NotLiftable;
        }

        loot.ToggleMark();
        LiftIfReady(loot);

        return HeistFailure.None;
    }

    public HeistFailure LiftMoon()
    {
        Loot moon = _table.Find(LootKind.Moon);

        return moon == null ? HeistFailure.NotLiftable : StartLift(moon);
    }

    // 바닥에 있는 만큼만 줍고 주운 값을 돌려준다. 외상이 있으면 그것부터 줄어든다.
    public decimal Collect(decimal amount)
    {
        return IsFinished ? 0m : _purse.PickUp(amount);
    }

    // 수금개미가 동전에 닿았을 때 부른다. 쌓인 몫과 바닥 돈을 넘지 않는다.
    public decimal CollectByCollector(decimal amount)
    {
        decimal collected = Collect(Math.Min(amount, CollectorAllowance));
        _allowance.Spend(collected);

        return collected;
    }

    // 개미의 걷는 시간이 강화와 암시장 물건에 달려 있어 개미를 마지막에 되살린다.
    private void Apply(HeistSnapshot snapshot)
    {
        _purse.Restore(snapshot);
        _goldenOrder.Restore(snapshot.TheftsByLoot);
        StageIndex = snapshot.StageIndex;
        UnlockedLoot = snapshot.UnlockedLoot;
        ErrandLoot = snapshot.ErrandLoot;
        IsFinished = snapshot.IsFinished;

        Levels.Restore(snapshot.CountsByPurchase);
        Market.Restore(snapshot);
        _table.Restore(snapshot.Loots);
        _crew.Restore(snapshot.Ants, Stage);
    }

    private HeistFailure Pay(Money cost)
    {
        return _purse.TryPay(cost) ? HeistFailure.None : HeistFailure.NotEnoughMoney;
    }

    private HeistFailure Place(LootKind kind, bool isOnCredit)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (kind > UnlockedLoot || kind == LootKind.Moon)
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

        Money cost = new(_prices.Loots[(int)kind].PlaceCost);

        if (isOnCredit)
        {
            _purse.Borrow(cost);
        }
        else if (!_purse.TryPay(cost))
        {
            return HeistFailure.NotEnoughMoney;
        }

        _table.Place(kind, _goldenOrder.TryTakeGold(kind));
        _placeWaitSeconds = _prices.Tuning.PlaceIntervalSeconds;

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

        double liftSeconds = _stats.CalculateLiftSeconds(Stage, _prices.Loots[(int)loot.Kind]);
        loot.StartLift(liftSeconds);
        _crew.Rally(loot, liftSeconds);

        return HeistFailure.None;
    }

    private void PlaceMoon()
    {
        if (IsMoonPending && _prices.Loots[(int)LootKind.Moon].Cells <= FreeCells)
        {
            _table.Place(LootKind.Moon);
        }
    }

    private void RunErrand()
    {
        if (ErrandLoot.HasValue && Levels.GetCount(HeistPurchase.Errand) > 0)
        {
            // 빚은 유저가 눌러서만 생긴다.
            Place(ErrandLoot.Value, false);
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
            LiftIfReady(loot);
        }

        foreach (Loot loot in _table.Loots)
        {
            if (loot.RemainingPieces == 0)
            {
                _crew.Release(loot);
                CountTheft(loot.Kind);
            }
        }

        _table.RemoveEmpty();
    }

    // 뜯어 없애도 통째로 들어도 센다.
    private void CountTheft(LootKind kind)
    {
        if (kind != LootKind.Moon && Market.GetCount(ShopItem.GoldenOrder) > 0)
        {
            _goldenOrder.AddTheft(kind);
        }
    }

    // 통째로 든 값도 바닥 돈이 되어 주워야 한다. 달은 판이 끝나 더 주울 수 없으므로 바로 잔액이 된다.
    private void FinishLift(Loot loot, double seconds)
    {
        int pieces = loot.AdvanceLift(seconds);

        if (pieces == 0)
        {
            return;
        }

        Money amount = new(pieces * GetPiecePrice(loot));

        if (loot.Kind == LootKind.Moon)
        {
            _purse.Receive(amount);
            IsFinished = true;
            return;
        }

        _purse.DropToGround(amount);
        _crew.BlockHole(_prices.Loots[(int)loot.Kind].HoleBlockSeconds);
    }

    // 지정한 장물은 바로, 저절로 드는 장물은 붉은 빛이 보일 만큼 기다렸다 든다. 달은 직접 들어야 한다.
    private void LiftIfReady(Loot loot)
    {
        bool isAuto = Levels.GetCount(HeistPurchase.Boss) > 0
            || StageIndex >= _prices.Loots[(int)loot.Kind].AutoLiftStageIndex;
        bool isAutoReady = isAuto && loot.LiftableSeconds >= _prices.Tuning.BossDelaySeconds;

        if (loot.Kind != LootKind.Moon && (loot.IsMarked || isAutoReady))
        {
            StartLift(loot);
        }
    }
}
