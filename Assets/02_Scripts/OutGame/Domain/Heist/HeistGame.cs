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
    private readonly LiftYard _lifts;
    private double _placeWaitSeconds;

    public Money Balance { get; private set; }

    // 구멍에 들어갔지만 아직 줍지 않은 돈이다.
    public Money GroundMoney { get; private set; }
    public int StageIndex { get; private set; }
    public LootKind UnlockedLoot { get; private set; }
    public LootKind? ErrandLoot { get; private set; }
    public bool IsFinished { get; private set; }

    // 달이 들어가며 바닥에 생긴 마지막 돈다발의 값이다. 이어 연 판에서는 0이다.
    public decimal FinalAmount { get; private set; }

    // 지금 박자를 맞추는 장물이다. 없으면 null이다.
    public Loot BeatLoot => _lifts.BeatLoot;
    public CrewLevels Levels { get; }
    public CardLoadout Cards { get; }
    public CardSkills Skills { get; }
    public BlackMarket Market { get; }
    public IReadOnlyList<Loot> Loots => _table.Loots;
    public IReadOnlyList<ColonyAnt> Ants => _crew.Ants;
    public IReadOnlyList<ColonyAnt> HoleQueue => _crew.HoleQueue;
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
        Cards = new CardLoadout(new CardTuning());
        _stats = new CrewStats(prices.Tuning, Levels, Market, random, Cards);
        _table = new LootTable(prices.Loots);
        _crew = new AntCrew(prices, _stats, _table);
        _lifts = new LiftYard(prices, _stats, _crew, _table, Levels, OnLootArrived);
        Skills = new CardSkills(prices, Cards, _stats, _crew, _table, _lifts);
        Skills.Arrived += OnSkillsArrived;
        Skills.Swept += OnSkillsSwept;
        Balance = new Money(0m);
        GroundMoney = new Money(0m);
        _table.Place(LootKind.Sugar);

        for (int i = 0; i < prices.Tuning.StartingWorkerCount; i++)
        {
            _crew.Add(ColonyAntKind.Worker, Stage);
        }
    }

    // 저장한 판을 되살린다. 개미가 물고 있던 짐은 이미 바닥 돈에 들어 있고, 들던 장물은 내려놓은 상태가 된다.
    public static HeistGame Restore(HeistPriceTable prices, Random random, HeistSnapshot snapshot)
    {
        HeistGame game = new(prices, random);
        game.Apply(snapshot);

        return game;
    }

    // 물고 있는 짐은 바닥 돈에 더해 담고, 이 판의 바닥 돈은 바꾸지 않는다.
    public HeistSnapshot CreateSnapshot()
    {
        Dictionary<HeistPurchase, int> countsByPurchase = new();
        Dictionary<ShopItem, int> countsByItem = new();
        List<HeistAntSnapshot> ants = new();
        List<HeistLootSnapshot> loots = new();
        Money groundMoney = GroundMoney.Add(new Money(Skills.FlyingAmount));

        foreach (HeistPurchase purchase in Enum.GetValues(typeof(HeistPurchase)))
        {
            if (Levels.GetCount(purchase) > 0)
            {
                countsByPurchase.Add(purchase, Levels.GetCount(purchase));
            }
        }

        foreach (ShopItem item in Enum.GetValues(typeof(ShopItem)))
        {
            if (Market.GetCount(item) > 0)
            {
                countsByItem.Add(item, Market.GetCount(item));
            }
        }

        foreach (ColonyAnt ant in _crew.Ants)
        {
            ants.Add(ant.CreateSnapshot());
            groundMoney = groundMoney.Add(new Money(ant.CargoAmount));
        }

        foreach (Loot loot in _table.Loots)
        {
            loots.Add(new HeistLootSnapshot
            {
                Kind = loot.Kind,
                RemainingPieces = loot.RemainingPieces,
                IsMarked = loot.IsMarked
            });
        }

        return new HeistSnapshot
        {
            StageIndex = StageIndex,
            Balance = Balance,
            GroundMoney = groundMoney,
            UnlockedLoot = UnlockedLoot,
            ErrandLoot = ErrandLoot,
            IsFinished = IsFinished,
            LiftedKinds = new List<LootKind>(_lifts.LiftedKinds),
            CountsByPurchase = countsByPurchase,
            Ants = ants,
            Loots = loots,
            CountsByItem = countsByItem,
            EquipmentByKind = new Dictionary<ColonyAntKind, ShopItem>(Market.EquipmentByKind),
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
        _lifts.Step(seconds);
        GroundMoney = GroundMoney.Add(new Money(_crew.Advance(seconds, Stage)));
        Skills.Advance(seconds);
        _lifts.Advance(seconds, StageIndex);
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

    public bool CanPay(Money cost) => !IsFinished && Balance.CanAfford(cost);

    public bool HasRoom(LootKind kind) => !IsMoonPending && _prices.Loots[(int)kind].Cells <= FreeCells;

    // 달은 열면 저절로 놓이므로 여기서 놓지 않는다. 달이 칸을 기다리는 동안은 다른 장물도 받지 않는다.
    public HeistFailure PlaceLoot(LootKind kind)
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

    public bool CanLift(Loot loot) => _lifts.CanLift(loot);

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
        _lifts.LiftIfReady(loot, StageIndex);

        return HeistFailure.None;
    }

    public HeistFailure LiftMoon()
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        Loot moon = _table.Find(LootKind.Moon);

        return moon == null ? HeistFailure.NotLiftable : _lifts.Start(moon, Stage);
    }

    // 부르지 않으면 모든 장물이 박자 없이 옮겨진다. 박자를 입력받는 화면이 판을 열 때 부른다.
    public void RequireBeat() => _lifts.RequireBeat();

    public void AdvanceBeat(bool isLastBeat) => _lifts.AdvanceBeat(isLastBeat);

    public void RestartBeat() => _lifts.RestartBeat();

    // 바닥에 있는 만큼만 잔액으로 옮기고 옮긴 값을 돌려준다.
    public decimal Collect(decimal amount)
    {
        Money collected = new(Math.Min(amount, GroundMoney.Amount));
        GroundMoney = GroundMoney.Subtract(collected);
        Balance = Balance.Add(collected);

        return collected.Amount;
    }

    // 수금개미가 동전에 닿았을 때 부른다. 쌓인 몫과 바닥 돈을 넘지 않는다.
    public decimal CollectByCollector(decimal amount)
    {
        // 마지막 돈다발은 플레이어가 직접 줍는다.
        if (IsFinished)
        {
            return 0m;
        }

        decimal collected = Collect(Math.Min(amount, CollectorAllowance));
        _allowance.Spend(collected);

        return collected;
    }

    // 개미의 걷는 시간이 강화와 암시장 물건에 달려 있어 개미를 마지막에 되살린다.
    private void Apply(HeistSnapshot snapshot)
    {
        Balance = snapshot.Balance;
        GroundMoney = snapshot.GroundMoney;
        StageIndex = snapshot.StageIndex;
        UnlockedLoot = snapshot.UnlockedLoot;
        ErrandLoot = snapshot.ErrandLoot;
        IsFinished = snapshot.IsFinished;
        _lifts.Restore(snapshot.LiftedKinds);

        foreach (KeyValuePair<HeistPurchase, int> pair in snapshot.CountsByPurchase)
        {
            for (int i = 0; i < pair.Value; i++)
            {
                Levels.Add(pair.Key);
            }
        }

        Market.Restore(snapshot);
        _table.Restore(snapshot.Loots);
        _crew.Restore(snapshot.Ants, Stage);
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
            PlaceLoot(ErrandLoot.Value);
        }
    }

    // 통째로 든 값은 바닥 돈이 되어 주워야 한다. 달이 들어가면 판이 끝난다.
    private void OnLootArrived(Loot loot, int pieces)
    {
        LootSpec spec = _prices.Loots[(int)loot.Kind];
        Money amount = new(pieces * spec.PiecePrice);
        GroundMoney = GroundMoney.Add(amount);

        if (loot.Kind != LootKind.Moon)
        {
            _crew.BlockHole(spec.HoleBlockSeconds);
            Skills.Strike(loot, Stage);
            return;
        }

        FinalAmount = amount.Amount;
        IsFinished = true;
        _crew.Dismiss(loot);
        OnSkillsArrived(Skills.Land());
    }

    private void OnSkillsArrived(decimal amount) => GroundMoney = GroundMoney.Add(new Money(amount));

    private void OnSkillsSwept() => Collect(GroundMoney.Amount);
}
