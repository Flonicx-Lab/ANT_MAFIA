using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 새 엔진의 규칙 표에 적힌 「보이면 틀린 것」을 확인한다.
public class HeistManagerTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Loots[(int)LootKind.Sugar].PlaceCost = 0m; // 돈을 벌지 않고도 장물을 깔아 규칙만 본다
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    private HeistManager CreateGame() => new(_prices, new Random(1));

    private static void Run(HeistManager heist, double seconds)
    {
        for (int i = 0; i < seconds * 10; i++)
        {
            heist.Advance(0.1);
        }
    }

    // 줍고 진짜 장물을 누르기만 하면서 잔액을 모은다.
    private static void Earn(HeistManager heist, decimal amount)
    {
        for (int i = 0; i < 100000 && heist.Money.Balance.Amount < amount; i++)
        {
            heist.Advance(0.1);
            heist.Money.Collect(heist.Money.GroundMoney.Amount);
            heist.Loot.Loots.ToList().ForEach(loot => heist.Lift.Steal(loot));

            if (heist.Loot.Loots.Count == 0)
            {
                heist.Loot.PlaceLoot(LootKind.Sugar);
            }
        }
    }

    private HeistManager Open(params HeistLootSnapshot[] loots)
    {
        HeistSnapshot snapshot = CreateGame().CreateSnapshot();
        snapshot.Loots = loots;

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }

    private static HeistLootSnapshot Treasure(LootKind kind, int pieces)
    {
        return new HeistLootSnapshot { Kind = kind, RemainingPieces = pieces, IsTreasure = true };
    }

    private LootTable PlaceLoots(params LootKind[] kinds)
    {
        LootTable table = new(_prices.Loots, new Random(1));

        foreach (LootKind kind in kinds)
        {
            table.Place(kind);
        }

        return table;
    }

    private static void AssertBiteOrder(LootTable table, ColonyAntKind antKind, params int[] spotIndexes)
    {
        HashSet<Loot> full = new();

        foreach (int spotIndex in spotIndexes)
        {
            Loot target = table.FindBiteTarget(antKind, loot => !full.Contains(loot));
            Assert.That(target.SpotIndex, Is.EqualTo(spotIndex));
            full.Add(target);
        }
    }

    // 줍는 규칙만 보므로 두 번째 구역에서 바로 산다.
    private HeistManager CreateGameWithCollector()
    {
        _prices.Purchases[HeistPurchase.Collector].StageIndex = 1;
        _prices.Purchases[HeistPurchase.Collector].FirstCost = 130m;
        HeistManager heist = CreateGame();
        Earn(heist, _prices.Stages[1].ExpandCost);
        heist.Zone.ExpandStage();
        Earn(heist, 130m);
        Assert.That(heist.Shop.Buy(HeistPurchase.Collector), Is.EqualTo(HeistFailure.None));

        return heist;
    }

    [Test]
    public void StartsWithNothingToSpend()
    {
        HeistManager heist = CreateGame();

        Assert.That(heist.Money.Balance.Amount, Is.Zero);
        Assert.That(heist.Ant.Ants.Count, Is.EqualTo(2));
        Assert.That(heist.Loot.Loots.Single().Kind, Is.EqualTo(LootKind.Sugar));
        Assert.That(heist.Shop.Buy(HeistPurchase.Worker), Is.EqualTo(HeistFailure.NotEnoughMoney));
    }

    [Test]
    public void MoneyAppearsOnlyAfterPieceEntersHole()
    {
        HeistManager heist = CreateGame();

        Run(heist, 5.8);
        Assert.That(heist.Loot.Loots[0].RemainingPieces, Is.LessThan(12));
        Assert.That(heist.Money.GroundMoney.Amount, Is.Zero);

        Run(heist, 3.0);
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(2m));
        Assert.That(heist.Money.Balance.Amount, Is.Zero);
    }

    // 바닥이 가득 차면 화면은 여러 짐의 값을 동전 하나에 더해 한 번에 줍는다.
    [Test]
    public void CollectingMergedCoinPaysSumOnce()
    {
        HeistManager heist = CreateGame();
        Run(heist, 7.0);
        decimal mergedAmount = heist.Money.GroundMoney.Amount;

        Assert.That(mergedAmount, Is.EqualTo(2m));
        Assert.That(heist.Money.Collect(mergedAmount), Is.EqualTo(mergedAmount));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(mergedAmount));
        Assert.That(heist.Money.Collect(mergedAmount), Is.Zero);
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(mergedAmount));
    }

    [Test]
    public void HoleTakesPiecesInArrivalOrder()
    {
        _prices.Tuning.StartingWorkerCount = 6;
        _prices.Tuning.HolePerSecond = 0.3;
        HeistManager heist = CreateGame();
        List<ColonyAnt> arrived = new();
        int deliveredCount = 0;

        for (int i = 0; i < 600; i++)
        {
            AntState[] previousStates = heist.Ant.Ants.Select(ant => ant.State).ToArray();
            heist.Loot.PlaceLoot(LootKind.Sugar);
            heist.Advance(0.1);

            for (int j = 0; j < previousStates.Length; j++)
            {
                if (previousStates[j] == AntState.Carrying && heist.Ant.Ants[j].State != AntState.Carrying)
                {
                    arrived.Add(heist.Ant.Ants[j]);
                }
            }

            for (int j = 0; j < previousStates.Length; j++)
            {
                bool wasLoaded = previousStates[j] is AntState.Carrying or AntState.Queuing;

                if (wasLoaded && heist.Ant.Ants[j].State == AntState.Returning)
                {
                    Assert.That(heist.Ant.Ants[j], Is.SameAs(arrived[0]));
                    arrived.RemoveAt(0);
                    deliveredCount++;
                }
            }

            Assert.That(heist.Ant.HoleQueue, Is.EqualTo(arrived));
        }

        Assert.That(deliveredCount, Is.GreaterThan(12));
    }

    [Test]
    public void WorkerTakesNearestLoot()
    {
        LootTable table = PlaceLoots(LootKind.Sugar, LootKind.Donut);

        AssertBiteOrder(table, ColonyAntKind.Worker, 0, 1);
    }

    // 자리가 찬 장물을 하나씩 빼며 다음에 고르는 것까지 본다.
    [Test]
    public void SoldierTakesLootWithMostPiecesLeft()
    {
        LootTable table = PlaceLoots(LootKind.Sugar, LootKind.Watermelon, LootKind.Donut, LootKind.Sugar);
        table.Loots[1].TakePieces(395);

        AssertBiteOrder(table, ColonyAntKind.Soldier, 2, 0, 3, 1);
    }

    [Test]
    public void WingedTakesFarthestLootOfMostExpensiveKind()
    {
        LootTable table = PlaceLoots(LootKind.Donut, LootKind.Sugar, LootKind.Donut, LootKind.Sugar);
        table.Loots[2].TakePieces(50);

        AssertBiteOrder(table, ColonyAntKind.Winged, 2, 0, 3, 1);
    }

    [Test]
    public void CollectorAllowanceDoesNotTouchBalanceUntilPickedUp()
    {
        HeistManager heist = CreateGameWithCollector();
        decimal balance = heist.Money.Balance.Amount;
        decimal pieces = (decimal)_prices.Tuning.CollectorPiecesPerSecondByCount[0];

        Run(heist, 1.0);
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(balance));
        Assert.That(heist.Money.CollectorAllowance, Is.EqualTo(pieces * heist.Money.ReferenceAmount));

        Run(heist, 10.0);
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(balance));
        Assert.That(heist.Money.CollectorAllowance, Is.EqualTo(3m * pieces * heist.Money.ReferenceAmount));
    }

    [Test]
    public void CollectorCannotPickMoreThanAllowanceOrGround()
    {
        HeistManager heist = CreateGameWithCollector();
        heist.Money.Collect(heist.Money.GroundMoney.Amount);
        decimal balance = heist.Money.Balance.Amount;

        Run(heist, 3.0);
        decimal ground = heist.Money.GroundMoney.Amount;
        decimal allowance = heist.Money.CollectorAllowance;
        decimal picked = heist.Money.CollectByCollector(1000m);

        Assert.That(picked, Is.EqualTo(Math.Min(ground, allowance)));
        Assert.That(heist.Money.CollectorAllowance, Is.EqualTo(allowance - picked));
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(ground - picked));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(balance + picked));
        Assert.That(heist.Money.CollectByCollector(1000m), Is.Zero);
    }

    [Test]
    public void HoneyPotShareFollowsHoleRate()
    {
        CrewLevels levels = new(_prices.Purchases);
        CrewStats stats = new(_prices, levels, HeistTestPrices.CreateMarket(_prices, new Random(1)), new Random(1));

        Assert.That(stats.CalculateHoneyPotShare(false), Is.Zero);

        levels.Add(HeistPurchase.HoneyPot);
        levels.Add(HeistPurchase.HoleWidth); // 넓힌 굴은 큰 장물만 받고 줄은 줄이지 않는다

        double added = _prices.Tuning.HoneyPotRate;
        Assert.That(stats.CalculateHoneyPotShare(false), Is.EqualTo(added / (1d + added)).Within(0.0001));
        Assert.That(stats.CalculateHoneyPotShare(true), Is.EqualTo(1d));
    }

    [Test]
    public void NewLootTakesSmallestEmptySpot()
    {
        LootTable table = new(_prices.Loots, new Random(1));
        table.Place(LootKind.Sugar);
        table.Place(LootKind.Sugar);
        table.Place(LootKind.Sugar);
        table.Loots[1].TakePieces(int.MaxValue);
        table.RemoveEmpty();

        table.Place(LootKind.Sugar);

        Assert.That(table.Loots.Select(loot => loot.SpotIndex), Is.EqualTo(new[] { 0, 2, 1 }));
    }

    [Test]
    public void FillsNineMoreCellsAndRejectsTenth()
    {
        HeistManager heist = CreateGame();

        for (int i = 0; i < 9; i++)
        {
            heist.Advance(0.15);
            Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
        }

        heist.Advance(0.15);
        Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.NotEnoughSpace));
        Assert.That(heist.Loot.Loots.Select(loot => loot.RemainingPieces), Is.All.EqualTo(12));
    }

    [Test]
    public void PlacingStopsAtCellLimit()
    {
        HeistManager heist = CreateGame();

        for (int i = 0; i < 9; i++)
        {
            Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
            Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.Not.EqualTo(HeistFailure.None));
            heist.Advance(0.2);
        }

        Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.NotEnoughSpace));
    }

    [Test]
    public void ErrandRestsWhileEveryAntHasBiteSpot()
    {
        _prices.Purchases[HeistPurchase.Errand].FirstCost = 0m;
        _prices.Purchases[HeistPurchase.Errand].StageIndex = 0;
        HeistManager heist = CreateGame();
        heist.Loot.SelectErrandLoot(LootKind.Sugar);

        Run(heist, 1.0);
        Assert.That(heist.Loot.Loots.Count, Is.EqualTo(1));

        heist.Shop.Buy(HeistPurchase.Errand);
        Run(heist, 0.2);
        Assert.That(heist.Loot.ErrandPlacedCount, Is.Zero, "무는 자리가 넉넉하면 쉰다");
    }

    // 장물이 없어질 때까지 줍지 않고, 끝에 모두 주운 뒤 돈을 남김없이 쓴 판이다.
    private HeistManager CreateEmptiedGame(decimal sugarCost)
    {
        _prices.Loots[(int)LootKind.Sugar].PlaceCost = sugarCost;
        HeistManager heist = CreateGame();

        for (int i = 0; i < 6000 && heist.Loot.Loots.Count > 0; i++)
        {
            heist.Advance(0.1);
        }

        return heist;
    }

    [Test]
    public void StrandedRunGetsOneFreeSugar()
    {
        HeistManager heist = CreateEmptiedGame(100m);
        Run(heist, 20.0);
        Assert.That(heist.Loot.Loots, Is.Empty, "바닥에 주울 돈이 남아 있으면 거저 주지 않는다");

        heist.Money.Collect(heist.Money.GroundMoney.Amount);
        Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.NotEnoughMoney));
        decimal balance = heist.Money.Balance.Amount;
        heist.Advance(0.1);

        Assert.That(heist.Loot.Loots.Single().Kind, Is.EqualTo(LootKind.Sugar));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(balance));

        Run(heist, 1.0);
        Assert.That(heist.Loot.Loots.Count, Is.EqualTo(1));
    }

    [Test]
    public void PlayerWhoCanPayGetsNoFreeSugar()
    {
        HeistManager heist = CreateEmptiedGame(2m);
        Run(heist, 20.0);
        heist.Money.Collect(heist.Money.GroundMoney.Amount);
        Run(heist, 5.0);

        Assert.That(heist.Loot.Loots, Is.Empty);
        Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void OpeningLootPlacesFirstOneForFree()
    {
        HeistManager heist = CreateGame();
        Earn(heist, _prices.Stages[1].ExpandCost);
        heist.Zone.ExpandStage();
        decimal openCost = _prices.Loots[(int)LootKind.Donut].OpenCost;
        Earn(heist, openCost);
        decimal balance = heist.Money.Balance.Amount;

        Assert.That(heist.Loot.UnlockNextLoot(), Is.EqualTo(HeistFailure.None));

        Assert.That(heist.Loot.Loots.Count(loot => loot.Kind == LootKind.Donut), Is.EqualTo(1));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(balance - openCost));
    }

    [Test]
    public void FirstLootWaitsForRoomAcrossSave()
    {
        HeistSnapshot full = CreateGame().CreateSnapshot();
        full.StageIndex = 1;
        full.Balance = new Money(_prices.Loots[(int)LootKind.Donut].OpenCost);
        full.Loots = Enumerable.Range(0, 20)
            .Select(_ => new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 1 }).ToArray();
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), full);
        Assert.That(heist.Loot.UnlockNextLoot(), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Loot.Loots.Any(loot => loot.Kind == LootKind.Donut), Is.False);

        heist = HeistManager.Restore(_prices, new Random(1), heist.CreateSnapshot());

        for (int i = 0; i < 600 && heist.Loot.Loots.All(loot => loot.Kind != LootKind.Donut); i++)
        {
            heist.Advance(0.1);
            Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.Not.EqualTo(HeistFailure.None), "밀린 자리를 빼앗지 않는다");
        }

        Assert.That(heist.Loot.Loots.Count(loot => loot.Kind == LootKind.Donut), Is.EqualTo(1));
        Assert.That(heist.CreateSnapshot().OwedLoot, Is.Null);
    }

    [Test]
    public void MoonBittenAwayIsPlacedAgain()
    {
        HeistSnapshot snapshot = CreateGame().CreateSnapshot();
        snapshot.StageIndex = (int)LootKind.Moon;
        snapshot.UnlockedLoot = LootKind.Moon;
        snapshot.Loots = Array.Empty<HeistLootSnapshot>();
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        heist.Advance(0.1);
        Assert.That(heist.Loot.Loots.Single().Kind, Is.EqualTo(LootKind.Moon));

        heist.Loot.Loots[0].TakePieces(int.MaxValue);
        heist.Advance(0.1);
        heist.Advance(0.1);
        Assert.That(heist.Loot.Loots.Single().RemainingPieces, Is.EqualTo(_prices.Loots[(int)LootKind.Moon].Pieces));
    }

    [Test]
    public void StageGatesAntsAndLoots()
    {
        HeistManager heist = CreateGame();

        Assert.That(heist.Shop.Buy(HeistPurchase.Soldier), Is.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(heist.Loot.UnlockNextLoot(), Is.EqualTo(HeistFailure.NotUnlocked));
    }

    [Test]
    public void AntEvolvesOnceAfterFiveCarries()
    {
        HeistManager heist = CreateGame();

        Earn(heist, 20m);

        Assert.That(heist.Ant.Ants.Select(ant => ant.Evolution), Is.All.EqualTo(AntEvolution.Sugar));
    }

    [Test]
    public void TreasureWaitsForPressAndPaysOnGround()
    {
        _prices.Loots[0].BiteSeconds = 100;
        _prices.Tuning.LiftStrength = 0.4;
        HeistManager heist = Open(Treasure(LootKind.Sugar, 6));
        Loot sugar = heist.Loot.Loots[0];

        Run(heist, 3.0);
        Assert.That(heist.Lift.Steal(sugar), Is.EqualTo(HeistFailure.NotLiftable));

        _prices.Tuning.LiftStrength = 2;
        Run(heist, 5.0);
        Assert.That(sugar.IsKept, Is.True);
        Assert.That(sugar.IsBeingLifted, Is.False);
        Assert.That(sugar.RemainingPieces, Is.EqualTo(6));

        Assert.That(heist.Lift.Steal(sugar), Is.EqualTo(HeistFailure.None));
        Assert.That(sugar.IsBeingLifted, Is.True);
        Assert.That(heist.Lift.Steal(sugar), Is.EqualTo(HeistFailure.NotLiftable));
        Assert.That(heist.Money.GroundMoney.Amount, Is.Zero);

        Run(heist, 5.0);
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(6m));
        Assert.That(heist.Money.Balance.Amount, Is.Zero);
        Assert.That(heist.Loot.Loots, Is.Empty);

        heist.Money.Collect(100m);
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void OnlyTreasureCanBeStolenBeforeFirstTheft()
    {
        _prices.Loots[0].BiteSeconds = 100;
        HeistManager heist = Open(new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 6 });

        Run(heist, 5.0);

        Assert.That(heist.Lift.CanLift(heist.Loot.Loots[0]), Is.False);
        Assert.That(heist.Lift.Steal(heist.Loot.Loots[0]), Is.EqualTo(HeistFailure.NotLiftable));
    }

    [Test]
    public void StolenKindsAreLiftedByThemselvesWhenStrongEnough()
    {
        _prices.Tuning.BossDelaySeconds = 0.2;
        HeistSnapshot snapshot = CreateGame().CreateSnapshot();
        snapshot.LiftedKinds = new[] { LootKind.Sugar, LootKind.Car };
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { [HeistPurchase.HoleWidth] = 4 };
        snapshot.Loots = Enum.GetValues(typeof(LootKind)).Cast<LootKind>().Where(kind => !SideLoot.IsSide(kind))
            .Select(kind => new HeistLootSnapshot { Kind = kind, RemainingPieces = 1 })
            .Append(new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 12 }).ToArray();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], 8).ToArray();
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        Run(heist, 0.5);

        Assert.That(heist.Loot.Loots.Where(loot => loot.IsBeingLifted).Select(loot => loot.Kind),
            Is.EqualTo(new[] { LootKind.Sugar, LootKind.Car }));
        Assert.That(heist.Loot.Loots.Last().IsBeingLifted, Is.False);

        snapshot.Loots = new[] { snapshot.Loots[snapshot.Loots.Count - 1] };
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], 20).ToArray();
        HeistManager strong = HeistManager.Restore(_prices, new Random(1), snapshot);
        Run(strong, 0.5);
        Assert.That(strong.Loot.Loots[0].IsBeingLifted, Is.True);
    }

    [Test]
    public void NearestAntIsCalledFirst()
    {
        _prices.Tuning.StartingWorkerCount = 9;
        HeistLootSnapshot sugar = new() { Kind = LootKind.Sugar, RemainingPieces = 12 };
        HeistManager heist = Open(sugar, sugar, Treasure(LootKind.Sugar, 12));

        for (int i = 0; i < 100 && heist.Ant.Ants.Any(ant => ant.State != AntState.Biting); i++)
        {
            heist.Advance(0.1);
        }

        // 12조각이 절반이 되게 해 진짜 장물을 드러낸다. 필요한 힘의 세 배를 부르므로 다섯 마리가 온다.
        _prices.Loots[0].Pieces = 24;
        _prices.Loots[0].BiteSeconds = 100;
        _prices.Tuning.LiftStrength = 1.21;
        heist.Advance(0.01);
        Loot last = heist.Loot.Loots[2];
        Assert.That(heist.Lift.Steal(last), Is.EqualTo(HeistFailure.None));

        Assert.That(heist.Ant.Ants.Where(ant => ant.LiftedLoot == last).Select(ant => ant.LastSpotIndex),
            Is.EquivalentTo(new[] { 2, 2, 2, 1, 1 }));
        Assert.That(heist.Ant.Ants.Count(ant => ant.State == AntState.Biting), Is.EqualTo(4));
    }

    [Test]
    public void HeavierLootTakesLongerToLift()
    {
        HeistLootSnapshot sugar = Treasure(LootKind.Sugar, 1);
        HeistLootSnapshot car = Treasure(LootKind.Car, 1);
        sugar.IsMarked = true;
        car.IsMarked = true;
        HeistManager heist = Open(sugar, car);

        heist.Advance(0.1);

        Assert.That(heist.Loot.Loots[0].LiftRemainingSeconds, Is.EqualTo(1.2 + (1 * 1.5 * 0.6)).Within(0.001));
        Assert.That(heist.Loot.Loots[1].LiftRemainingSeconds, Is.EqualTo(1.2 + (1 * 1.5 * 3.5)).Within(0.001));
    }

    [Test]
    public void RuleSlotDrawsAmongRemainingRules()
    {
        BlackMarket market = HeistTestPrices.CreateMarket(_prices, new Random(1));
        ShopItem first = market.FindOffer(ShopCategory.Rule).Value;
        int bargainCount = 0;

        while (market.FindOffer(ShopCategory.Rule) is ShopItem offer)
        {
            bargainCount += offer == ShopItem.Bargain ? 1 : 0;
            market.Take(ShopCategory.Rule);
        }

        Assert.That(bargainCount, Is.EqualTo(_prices.ShopItems.First(spec => spec.Item == ShopItem.Bargain).MaxCount));
        Assert.That(Enumerable.Range(0, 40).Select(seed => HeistTestPrices.CreateMarket(_prices, new Random(seed))
            .FindOffer(ShopCategory.Rule)).Distinct().Count(), Is.GreaterThan(1), $"첫 진열 {first}");
    }

    [Test]
    public void EquipmentAndMapFollowFixedOrder()
    {
        BlackMarket market = HeistTestPrices.CreateMarket(_prices, new Random(1));

        market.Take(ShopCategory.Equipment);
        market.Take(ShopCategory.Equipment);

        Assert.That(market.GetCount(ShopItem.LeatherBag), Is.EqualTo(1));
        Assert.That(market.GetCount(ShopItem.SteelTeeth), Is.EqualTo(1));
        Assert.That(market.FindOffer(ShopCategory.Equipment), Is.EqualTo(ShopItem.WheelShoes));
        Assert.That(market.FindOffer(ShopCategory.Map), Is.EqualTo(ShopItem.SecondHole));
    }
}
