using System;
using System.Collections.Generic;
using System.Linq;

// 새 엔진의 한 판에서 돈, 구역, 장물을 바꾸는 유일한 창구다.
public class HeistManager
{
    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly LootTable _table;
    private readonly AntCrew _crew;
    private readonly CollectorAllowance _allowance = new();
    private readonly IncomeMeter _income = new();
    private readonly HeistPurse _purse = new();
    private readonly ErrandDesk _errand = new();
    private readonly PlacingDesk _placing;
    private readonly LiftYard _lifts;
    private readonly LootLocks _locks = new();
    private readonly Turf _turf;

    public Money Balance => _purse.Balance;
    public Money GroundMoney => _purse.GroundMoney;
    public Money Debt => _purse.Debt;
    public int StageIndex => _turf.StageIndex;
    public LootKind UnlockedLoot => _locks.Unlocked;
    public LootKind? ErrandLoot => IsPlacingClosed ? null : _errand.Loot;

    public bool IsPlacingClosed => _placing.IsClosed;

    // 화면은 아래 두 횟수가 늘면 직원을 움직인다. 저장하지 않는다.
    public int ErrandPlacedCount => _errand.PlacedCount;
    public double ErrandReadyRatio => _errand.ReadyRatio;
    public int AutoLiftCount => _lifts.AutoLiftCount;
    public bool IsFinished { get; private set; }

    // 달이 들어가며 바닥에 생긴 돈의 값이다. 이어 연 판에서는 0이다.
    public decimal FinalAmount { get; private set; }

    // 지금 박자를 맞추는 장물이다. 없으면 null이다.
    public Loot BeatLoot => _lifts.BeatLoot;
    public CrewStats Stats => _stats;
    public CrewLevels Levels { get; }
    public HeistCards Cards { get; }
    public BlackMarket Market { get; }
    public TributeSafe Safe { get; }
    public CapoRanks Capos { get; }
    public TurfWar War { get; }
    public HenchmanCrew Henchmen { get; }
    public IReadOnlyList<Loot> Loots => _table.Loots;
    public IReadOnlyList<ColonyAnt> Ants => _crew.Ants;
    public IReadOnlyList<ColonyAnt> HoleQueue => _crew.HoleQueue;

    // 통째로 든 장물이 첫 구멍을 지나는 중이다.
    public bool IsHoleBlocked => _crew.IsHoleBlocked;

    // 달의 마지막 박자 동안 달을 들지 않는 개미가 멈춰 달을 본다. 박자를 입력받는 화면이 정한다.
    public bool IsCrewWatching
    {
        get => _crew.IsWatching;
        set => _crew.IsWatching = value;
    }

    public LootAura Aura => _crew.Aura;
    public decimal CollectorAllowance => _allowance.Amount;

    // 수금개미가 모두 1초에 줍는 값이다.
    public decimal CollectRate => _stats.CalculateCollectRate(ReferenceAmount, _income.PerSecond);

    // 이 판을 연 뒤 바닥에 떨어진 돈을 모두 더한 값이다.
    public decimal DroppedAmount => _purse.DroppedAmount;
    public int FreeCells => _placing.FreeCells;

    // 줍는 속도의 기준으로, 달을 뺀 가장 뒤쪽 장물의 한 입 값이다.
    public decimal ReferenceAmount
    {
        get
        {
            int lootIndex = Math.Min((int)UnlockedLoot, (int)LootKind.Car);

            return _prices.Loots[lootIndex].PiecePrice * (1 + Levels.GetCappedCount(HeistPurchase.Mouth));
        }
    }

    // 일할 장물도, 들어올 돈도, 각설탕을 놓을 돈도 없어 아무것도 할 수 없는 판이다. 들지 못하는 병은 일이 아니다.
    // 싸우는 동안에는 들 개미가 없을 뿐이라 막힌 판으로 보지 않는다.
    private bool IsStranded => !IsPlacingClosed && !War.IsFighting
        && _table.Loots.All(IsOutOfReach) && UnpaidMoney.Amount == 0m
        && !CanPay(new Money(_prices.Loots[(int)LootKind.Sugar].PlaceCost)) && !CanPlaceOnCredit(LootKind.Sugar);

    // 구멍에 들어갔거나 들어가는 중이어서 곧 주울 돈이다.
    private Money UnpaidMoney => GroundMoney.Add(
        new Money(Cards.Skills.FlyingAmount + Henchmen.FlyingAmount + _crew.CarriedAmount));

    public HeistManager(HeistPriceTable prices, Random random)
    {
        _prices = prices;
        _turf = new Turf(prices.Stages);
        Safe = new TributeSafe(prices);
        Levels = new CrewLevels(prices.Purchases);
        Market = new BlackMarket(prices.ShopItems, _turf, random);
        _stats = new CrewStats(prices, Levels, Market, random, new CardLoadout(prices.Tuning));
        _table = new LootTable(prices.Loots, random);
        _crew = new AntCrew(prices, _stats, _table);
        _placing = new PlacingDesk(prices, _locks, _table, _turf, _purse, Market);
        Capos = new CapoRanks(prices.Tuning, _crew, _purse);
        War = new TurfWar(_turf, _crew, _stats, random);
        _lifts = new LiftYard(prices, _stats, _crew, _table, OnLootArrived);
        _table.Emptied += _placing.CountTheft;
        _crew.LockBroken += OnCrewLockBroken;
        Cards = new HeistCards(prices, _stats, _crew, _table, _lifts, _purse, random);
        Henchmen = new HenchmanCrew(prices, _stats, _table, _lifts, Cards);
        _table.Place(LootKind.Sugar);

        for (int i = 0; i < prices.Tuning.StartingWorkerCount; i++)
        {
            _crew.Add(ColonyAntKind.Worker, _turf.Current);
        }
    }

    // 저장한 판을 되살린다. 개미가 물고 있던 짐은 이미 바닥 돈에 들어 있고, 들던 장물은 내려놓은 상태가 된다.
    public static HeistManager Restore(HeistPriceTable prices, Random random, HeistSnapshot snapshot)
    {
        HeistManager heist = new(prices, random);
        heist.Apply(snapshot);

        return heist;
    }

    // 물고 있는 짐은 바닥 돈에 더해 담고, 이 판의 바닥 돈은 바꾸지 않는다.
    public HeistSnapshot CreateSnapshot()
    {
        return new HeistSnapshot
        {
            StageIndex = StageIndex,
            Balance = Balance,
            Cards = Cards.CreateSnapshot(),
            GroundMoney = UnpaidMoney,
            Debt = Debt,
            SafeTribute = Safe.Tribute,
            SafeInterest = Safe.Interest,
            UnlockedLoot = UnlockedLoot,
            OpenedSideLoots = _locks.OpenedSides.ToArray(),
            ErrandLoot = ErrandLoot,
            OwedLoot = _placing.OwedLoot,
            IsFinished = IsFinished,
            LiftedKinds = new List<LootKind>(_lifts.LiftedKinds),
            PlacedCounts = _table.Treasures.CopyCounts(),
            CountsByPurchase = Levels.CopyCounts(),
            Ants = _crew.Ants.Select(ant => ant.CreateSnapshot()).ToArray(),
            Loots = _table.Loots.Select(loot => loot.CreateSnapshot()).ToArray(),
            CountsByItem = Market.CopyCounts(),
            TheftsByLoot = new Dictionary<LootKind, int>(_placing.GoldenOrder.TheftsByLoot),
            RuleOffer = Market.FindOffer(ShopCategory.Rule),
            Henchmen = Henchmen.Hired.ToArray()
        };
    }

    public void Advance(double seconds)
    {
        // 카드를 고르는 동안에는 아무것도 흐르지 않는다.
        if (IsFinished || seconds <= 0d || Cards.Deck.IsChoosing)
        {
            return;
        }

        _placing.Advance(seconds);
        _placing.PlaceFree(IsStranded);
        RunErrand(seconds);
        _lifts.Step(seconds);
        _purse.DropToGround(new Money(_crew.Advance(seconds, _turf.Current)));
        Cards.Advance(seconds);
        Henchmen.Advance(seconds, _purse);
        _lifts.Advance(seconds, StageIndex);
        War.Advance(seconds);
        Safe.Advance(seconds, StageIndex);

        // 달이 들어간 판은 카드가 결산을 가리고, 박자를 맞추는 동안은 카드가 박자를 끊으므로 띄우지 않는다.
        if (!IsFinished && BeatLoot == null)
        {
            Cards.Deck.Refresh();
        }

        _income.Advance(_purse.DroppedAmount, seconds);
        _allowance.Accrue(CollectRate, seconds);
    }

    // 싸우는 동안에는 받지 않는다. 돈을 내고 싸움도 이기면 두 구역을 넘어간다.
    public HeistFailure ExpandStage()
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        return War.IsFighting ? HeistFailure.Fighting : _turf.Buy(_purse);
    }

    public HeistFailure CheckAttack()
    {
        return IsFinished ? HeistFailure.RunFinished : War.CheckStart();
    }

    // 돈을 내지 않고 싸워서 넓힌다. 들던 장물은 모두 내려놓는다. 개미가 물고 있던 짐의 값은 바닥 돈이 된다.
    public HeistFailure AttackOwner()
    {
        HeistFailure failure = CheckAttack();

        if (failure == HeistFailure.None)
        {
            _lifts.PutDownAll();
            _purse.DropToGround(new Money(War.Start()));
        }

        return failure;
    }

    public HeistFailure PromoteCapo() => IsFinished ? HeistFailure.RunFinished : Capos.Promote();

    public HeistFailure UnlockNextLoot() => IsFinished ? HeistFailure.RunFinished : _placing.OpenNext();

    public HeistFailure OpenSideLoot(LootKind kind) => IsFinished ? HeistFailure.RunFinished : _placing.OpenSide(kind);

    public bool IsLootOpen(LootKind kind) => _locks.IsOpen(kind);

    public bool IsAlreadyPlaced(LootKind kind) => _placing.IsAlreadyPlaced(kind);

    // 화면이 오는 개미를 미리 보낼 때도 엔진과 같은 순서로 고른다.
    public Loot FindBiteTarget(ColonyAnt ant, Predicate<Loot> hasRoom) => _crew.FindBiteTarget(ant, hasRoom);

    public bool UsesSecondHole(Loot loot) => _stats.UsesSecondHole(loot.Kind);

    public decimal GetPiecePrice(Loot loot) => _stats.CalculatePiecePrice(loot, _prices.Loots[(int)loot.Kind]);

    public bool CanPay(Money cost) => !IsFinished && Balance.CanAfford(cost);

    public bool HasRoom(LootKind kind) => _placing.HasRoom(kind);

    public bool CanPlaceOnCredit(LootKind kind) => !IsFinished && _placing.CanPlaceOnCredit(kind);

    public HeistFailure PlaceLoot(LootKind kind)
    {
        bool isTooSoon = _placing.IsTooSoon && !_errand.HasPlacedLast;
        HeistFailure failure = Place(kind, CanPlaceOnCredit(kind), isTooSoon);
        _errand.FollowHand(failure);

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

    public HeistFailure Hire(Henchman henchman)
    {
        return IsFinished ? HeistFailure.RunFinished : Henchmen.Buy(henchman, _purse);
    }

    // 달이 구멍에 걸리면 더 벌 길이 없다. 넓힐 돈이 모자라면 있는 돈만 받아 판이 막히지 않게 한다.
    public Money GetCost(HeistPurchase purchase)
    {
        Money cost = Levels.GetCost(purchase);
        bool isLastResort = purchase == HeistPurchase.HoleWidth && !Balance.CanAfford(cost)
            && _table.Find(LootKind.Moon) is { IsJammed: true };

        return isLastResort ? Balance : cost;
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
    public void SelectErrandLoot(LootKind? kind) => _errand.Select(kind);

    // 맡길 수 있는 다음 장물로 바꾼다. 끝에는 쉬기가 있다.
    public void SelectNextErrandLoot() => _errand.SelectNext(_locks.ListErrandLoots());

    // 통째로 훔친 적이 있는 종류다.
    public bool HasLifted(LootKind kind) => _lifts.HasLifted(kind);

    public bool CanLift(Loot loot) => _lifts.CanLift(loot);

    // 드러난 진짜 장물만 훔친다. 개미가 모자라면 모이는 순간 든다.
    public HeistFailure Steal(Loot loot)
    {
        if (IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (!loot.IsTreasure || !loot.IsKept || loot.IsBeingLifted)
        {
            return HeistFailure.NotLiftable;
        }

        loot.Mark();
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

        return moon == null ? HeistFailure.NotLiftable : _lifts.Start(moon, _turf.Current);
    }

    // 뜯기는 달의 급소를 눌렀다. 한 조각이 크게 떨어지고, 들 수 있게 된 뒤에는 듣지 않는다.
    public bool RaidMoon() => !IsFinished && Cards.Skills.TryRaid(_table.Find(LootKind.Moon));

    // 부르지 않으면 모든 장물이 박자 없이 옮겨진다. 박자를 입력받는 화면이 판을 열 때 부른다.
    public void RequireBeat() => _lifts.RequireBeat();

    public void AdvanceBeat(bool isLastBeat) => _lifts.AdvanceBeat(isLastBeat);

    public void RestartBeat() => _lifts.RestartBeat();

    public Money EmptySafe() => IsFinished ? new Money(0m) : Safe.EmptyInto(_purse);

    // 바닥에 있는 만큼만 줍고 바닥에서 줄어든 값을 돌려준다. 외상이 있으면 그것부터 줄어든다.
    public decimal Collect(decimal amount) => _purse.PickUp(amount, Cards.Loadout.PickupMoneyRatio);

    // 수금개미가 동전에 닿았을 때 부른다. 쌓인 몫과 바닥 돈을 넘지 않는다.
    public decimal CollectByCollector(decimal amount)
    {
        // 달의 돈은 화면이 터뜨리며 한 번에 줍는다.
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
        _purse.Restore(snapshot);
        _turf.Restore(snapshot.StageIndex);
        Safe.Restore(snapshot);
        _locks.Restore(snapshot.UnlockedLoot, snapshot.OpenedSideLoots);
        _errand.Restore(snapshot.ErrandLoot, snapshot.UnlockedLoot);
        _placing.Restore(snapshot);
        IsFinished = snapshot.IsFinished;
        _lifts.Restore(snapshot.LiftedKinds);
        Levels.Restore(snapshot.CountsByPurchase);
        Market.Restore(snapshot);
        _table.Restore(snapshot);
        _crew.Restore(snapshot.Ants, _turf.Current);
        Capos.Restore(snapshot.Ants);
        Cards.Deck.Restore(snapshot.Cards ?? new CardSnapshot());
        Henchmen.Restore(snapshot.Henchmen);
    }

    private HeistFailure Pay(Money cost)
    {
        return _purse.TryPay(cost) ? HeistFailure.None : HeistFailure.NotEnoughMoney;
    }

    private HeistFailure Place(LootKind kind, bool isOnCredit, bool isTooSoon)
    {
        return IsFinished ? HeistFailure.RunFinished : _placing.Place(kind, isOnCredit, isTooSoon);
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
                    _errand.SelectNewest(UnlockedLoot);
                }

                break;
        }
    }

    private void RunErrand(double seconds)
    {
        int level = Levels.GetCount(HeistPurchase.Errand);

        if (IsPlacingClosed || level == 0)
        {
            return;
        }

        _errand.Rest(seconds, _stats.CalculateErrandRestSeconds(level));

        if (!_errand.TryTakeTurn() || _table.CountBiteSpots() >= Ants.Count)
        {
            return;
        }

        // 빚은 유저가 눌러서만 생긴다.
        if (Place(ErrandLoot.Value, false, _placing.IsTooSoon) == HeistFailure.None)
        {
            _errand.CountPlacement();
        }
    }

    private bool IsOutOfReach(Loot loot)
    {
        bool isStuckWhole = SideLoot.IsWholeOnly(loot.Kind) && !loot.IsBeingLifted
            && !(_lifts.CanLift(loot) && _stats.FitsHole(loot.Kind));

        return loot.IsJammed || isStuckWhole;
    }

    // 가방 안의 돈은 구멍을 거치지 않고 그 자리에서 쏟아진다.
    private void OnCrewLockBroken(Loot bag)
    {
        LootSpec spec = _prices.Loots[(int)bag.Kind];
        Cards.Deck.CountPieces(spec.Pieces);
        bag.Pay(Cards.Drop(spec.Pieces * spec.PiecePrice));
        _lifts.Remember(bag.Kind);
    }

    // 통째로 든 값은 바닥 돈이 되어 주워야 한다. 달이 들어가면 판이 끝난다.
    private void OnLootArrived(Loot loot, int pieces)
    {
        Cards.Deck.CountPieces(pieces);
        loot.Pay(Cards.Drop(pieces * GetPiecePrice(loot)));

        if (loot.Kind != LootKind.Moon)
        {
            _crew.BlockHole(_prices.Loots[(int)loot.Kind].HoleBlockSeconds);
            Cards.Skills.Strike(loot, _turf.Current);
            return;
        }

        FinalAmount = loot.PaidAmount;
        IsFinished = true;
        _crew.Dismiss(loot);
        Cards.Skills.Land();
        Henchmen.Land();
    }
}
