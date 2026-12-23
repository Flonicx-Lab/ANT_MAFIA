using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 새 엔진의 규칙 표에 적힌 「보이면 틀린 것」을 확인한다.
public class HeistGameTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Loots[(int)LootKind.Sugar].PlaceCost = 0m; // 돈을 벌지 않고도 장물을 깔아 규칙만 본다
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    private HeistGame CreateGame() => new(_prices, new Random(1));

    private static void Run(HeistGame game, double seconds)
    {
        for (int i = 0; i < seconds * 10; i++)
        {
            game.Advance(0.1);
        }
    }

    // 줍고 진짜 장물을 누르기만 하면서 잔액을 모은다.
    private static void Earn(HeistGame game, decimal amount)
    {
        for (int i = 0; i < 100000 && game.Balance.Amount < amount; i++)
        {
            game.Advance(0.1);
            game.Collect(game.GroundMoney.Amount);
            game.Loots.ToList().ForEach(loot => game.Steal(loot));

            if (game.Loots.Count == 0)
            {
                game.PlaceLoot(LootKind.Sugar);
            }
        }
    }

    private HeistGame Open(params HeistLootSnapshot[] loots)
    {
        HeistSnapshot snapshot = CreateGame().CreateSnapshot();
        snapshot.Loots = loots;

        return HeistGame.Restore(_prices, new Random(1), snapshot);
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
    private HeistGame CreateGameWithCollector()
    {
        _prices.Purchases[HeistPurchase.Collector].StageIndex = 1;
        _prices.Purchases[HeistPurchase.Collector].FirstCost = 130m;
        HeistGame game = CreateGame();
        Earn(game, _prices.Stages[1].ExpandCost);
        game.ExpandStage();
        Earn(game, 130m);
        Assert.That(game.Buy(HeistPurchase.Collector), Is.EqualTo(HeistFailure.None));

        return game;
    }

    [Test]
    public void StartsWithNothingToSpend()
    {
        HeistGame game = CreateGame();

        Assert.That(game.Balance.Amount, Is.Zero);
        Assert.That(game.Ants.Count, Is.EqualTo(2));
        Assert.That(game.Loots.Single().Kind, Is.EqualTo(LootKind.Sugar));
        Assert.That(game.Buy(HeistPurchase.Worker), Is.EqualTo(HeistFailure.NotEnoughMoney));
    }

    [Test]
    public void MoneyAppearsOnlyAfterPieceEntersHole()
    {
        HeistGame game = CreateGame();

        Run(game, 5.8);
        Assert.That(game.Loots[0].RemainingPieces, Is.LessThan(12));
        Assert.That(game.GroundMoney.Amount, Is.Zero);

        Run(game, 3.0);
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(2m));
        Assert.That(game.Balance.Amount, Is.Zero);
    }

    // 바닥이 가득 차면 화면은 여러 짐의 값을 동전 하나에 더해 한 번에 줍는다.
    [Test]
    public void CollectingMergedCoinPaysSumOnce()
    {
        HeistGame game = CreateGame();
        Run(game, 7.0);
        decimal mergedAmount = game.GroundMoney.Amount;

        Assert.That(mergedAmount, Is.EqualTo(2m));
        Assert.That(game.Collect(mergedAmount), Is.EqualTo(mergedAmount));
        Assert.That(game.Balance.Amount, Is.EqualTo(mergedAmount));
        Assert.That(game.Collect(mergedAmount), Is.Zero);
        Assert.That(game.Balance.Amount, Is.EqualTo(mergedAmount));
    }

    [Test]
    public void HoleTakesPiecesInArrivalOrder()
    {
        _prices.Tuning.StartingWorkerCount = 6;
        _prices.Tuning.HolePerSecond = 0.3;
        HeistGame game = CreateGame();
        List<ColonyAnt> arrived = new();
        int deliveredCount = 0;

        for (int i = 0; i < 600; i++)
        {
            AntState[] previousStates = game.Ants.Select(ant => ant.State).ToArray();
            game.PlaceLoot(LootKind.Sugar);
            game.Advance(0.1);

            for (int j = 0; j < previousStates.Length; j++)
            {
                if (previousStates[j] == AntState.Carrying && game.Ants[j].State != AntState.Carrying)
                {
                    arrived.Add(game.Ants[j]);
                }
            }

            for (int j = 0; j < previousStates.Length; j++)
            {
                bool wasLoaded = previousStates[j] is AntState.Carrying or AntState.Queuing;

                if (wasLoaded && game.Ants[j].State == AntState.Returning)
                {
                    Assert.That(game.Ants[j], Is.SameAs(arrived[0]));
                    arrived.RemoveAt(0);
                    deliveredCount++;
                }
            }

            Assert.That(game.HoleQueue, Is.EqualTo(arrived));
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
        HeistGame game = CreateGameWithCollector();
        decimal balance = game.Balance.Amount;
        decimal pieces = (decimal)_prices.Tuning.CollectorPiecesPerSecondByCount[0];

        Run(game, 1.0);
        Assert.That(game.Balance.Amount, Is.EqualTo(balance));
        Assert.That(game.CollectorAllowance, Is.EqualTo(pieces * game.ReferenceAmount));

        Run(game, 10.0);
        Assert.That(game.Balance.Amount, Is.EqualTo(balance));
        Assert.That(game.CollectorAllowance, Is.EqualTo(3m * pieces * game.ReferenceAmount));
    }

    [Test]
    public void CollectorCannotPickMoreThanAllowanceOrGround()
    {
        HeistGame game = CreateGameWithCollector();
        game.Collect(game.GroundMoney.Amount);
        decimal balance = game.Balance.Amount;

        Run(game, 3.0);
        decimal ground = game.GroundMoney.Amount;
        decimal allowance = game.CollectorAllowance;
        decimal picked = game.CollectByCollector(1000m);

        Assert.That(picked, Is.EqualTo(Math.Min(ground, allowance)));
        Assert.That(game.CollectorAllowance, Is.EqualTo(allowance - picked));
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(ground - picked));
        Assert.That(game.Balance.Amount, Is.EqualTo(balance + picked));
        Assert.That(game.CollectByCollector(1000m), Is.Zero);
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
        HeistGame game = CreateGame();

        for (int i = 0; i < 9; i++)
        {
            game.Advance(0.15);
            Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
        }

        game.Advance(0.15);
        Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.NotEnoughSpace));
        Assert.That(game.Loots.Select(loot => loot.RemainingPieces), Is.All.EqualTo(12));
    }

    [Test]
    public void PlacingStopsAtCellLimit()
    {
        HeistGame game = CreateGame();

        for (int i = 0; i < 9; i++)
        {
            Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
            Assert.That(game.PlaceLoot(LootKind.Sugar), Is.Not.EqualTo(HeistFailure.None));
            game.Advance(0.2);
        }

        Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.NotEnoughSpace));
    }

    [Test]
    public void ErrandRestsWhileEveryAntHasBiteSpot()
    {
        _prices.Purchases[HeistPurchase.Errand].FirstCost = 0m;
        _prices.Purchases[HeistPurchase.Errand].StageIndex = 0;
        HeistGame game = CreateGame();
        game.SelectErrandLoot(LootKind.Sugar);

        Run(game, 1.0);
        Assert.That(game.Loots.Count, Is.EqualTo(1));

        game.Buy(HeistPurchase.Errand);
        Run(game, 0.2);
        Assert.That(game.ErrandPlacedCount, Is.Zero, "무는 자리가 넉넉하면 쉰다");
    }

    // 장물이 없어질 때까지 줍지 않고, 끝에 모두 주운 뒤 돈을 남김없이 쓴 판이다.
    private HeistGame CreateEmptiedGame(decimal sugarCost)
    {
        _prices.Loots[(int)LootKind.Sugar].PlaceCost = sugarCost;
        HeistGame game = CreateGame();

        for (int i = 0; i < 6000 && game.Loots.Count > 0; i++)
        {
            game.Advance(0.1);
        }

        return game;
    }

    [Test]
    public void StrandedRunGetsOneFreeSugar()
    {
        HeistGame game = CreateEmptiedGame(100m);
        Run(game, 20.0);
        Assert.That(game.Loots, Is.Empty, "바닥에 주울 돈이 남아 있으면 거저 주지 않는다");

        game.Collect(game.GroundMoney.Amount);
        Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.NotEnoughMoney));
        decimal balance = game.Balance.Amount;
        game.Advance(0.1);

        Assert.That(game.Loots.Single().Kind, Is.EqualTo(LootKind.Sugar));
        Assert.That(game.Balance.Amount, Is.EqualTo(balance));

        Run(game, 1.0);
        Assert.That(game.Loots.Count, Is.EqualTo(1));
    }

    [Test]
    public void PlayerWhoCanPayGetsNoFreeSugar()
    {
        HeistGame game = CreateEmptiedGame(2m);
        Run(game, 20.0);
        game.Collect(game.GroundMoney.Amount);
        Run(game, 5.0);

        Assert.That(game.Loots, Is.Empty);
        Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void OpeningLootPlacesFirstOneForFree()
    {
        HeistGame game = CreateGame();
        Earn(game, _prices.Stages[1].ExpandCost);
        game.ExpandStage();
        decimal openCost = _prices.Loots[(int)LootKind.Donut].OpenCost;
        Earn(game, openCost);
        decimal balance = game.Balance.Amount;

        Assert.That(game.UnlockNextLoot(), Is.EqualTo(HeistFailure.None));

        Assert.That(game.Loots.Count(loot => loot.Kind == LootKind.Donut), Is.EqualTo(1));
        Assert.That(game.Balance.Amount, Is.EqualTo(balance - openCost));
    }

    [Test]
    public void FirstLootWaitsForRoomAcrossSave()
    {
        HeistSnapshot full = CreateGame().CreateSnapshot();
        full.StageIndex = 1;
        full.Balance = new Money(_prices.Loots[(int)LootKind.Donut].OpenCost);
        full.Loots = Enumerable.Range(0, 20)
            .Select(_ => new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 1 }).ToArray();
        HeistGame game = HeistGame.Restore(_prices, new Random(1), full);
        Assert.That(game.UnlockNextLoot(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.Loots.Any(loot => loot.Kind == LootKind.Donut), Is.False);

        game = HeistGame.Restore(_prices, new Random(1), game.CreateSnapshot());

        for (int i = 0; i < 600 && game.Loots.All(loot => loot.Kind != LootKind.Donut); i++)
        {
            game.Advance(0.1);
            Assert.That(game.PlaceLoot(LootKind.Sugar), Is.Not.EqualTo(HeistFailure.None), "밀린 자리를 빼앗지 않는다");
        }

        Assert.That(game.Loots.Count(loot => loot.Kind == LootKind.Donut), Is.EqualTo(1));
        Assert.That(game.CreateSnapshot().OwedLoot, Is.Null);
    }

    [Test]
    public void MoonBittenAwayIsPlacedAgain()
    {
        HeistSnapshot snapshot = CreateGame().CreateSnapshot();
        snapshot.StageIndex = (int)LootKind.Moon;
        snapshot.UnlockedLoot = LootKind.Moon;
        snapshot.Loots = Array.Empty<HeistLootSnapshot>();
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        game.Advance(0.1);
        Assert.That(game.Loots.Single().Kind, Is.EqualTo(LootKind.Moon));

        game.Loots[0].TakePieces(int.MaxValue);
        game.Advance(0.1);
        game.Advance(0.1);
        Assert.That(game.Loots.Single().RemainingPieces, Is.EqualTo(_prices.Loots[(int)LootKind.Moon].Pieces));
    }

    [Test]
    public void StageGatesAntsAndLoots()
    {
        HeistGame game = CreateGame();

        Assert.That(game.Buy(HeistPurchase.Soldier), Is.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(game.UnlockNextLoot(), Is.EqualTo(HeistFailure.NotUnlocked));
    }

    [Test]
    public void AntEvolvesOnceAfterFiveCarries()
    {
        HeistGame game = CreateGame();

        Earn(game, 20m);

        Assert.That(game.Ants.Select(ant => ant.Evolution), Is.All.EqualTo(AntEvolution.Sugar));
    }

    [Test]
    public void TreasureWaitsForPressAndPaysOnGround()
    {
        _prices.Loots[0].BiteSeconds = 100;
        _prices.Tuning.LiftStrength = 0.4;
        HeistGame game = Open(Treasure(LootKind.Sugar, 6));
        Loot sugar = game.Loots[0];

        Run(game, 3.0);
        Assert.That(game.Steal(sugar), Is.EqualTo(HeistFailure.NotLiftable));

        _prices.Tuning.LiftStrength = 2;
        Run(game, 5.0);
        Assert.That(sugar.IsKept, Is.True);
        Assert.That(sugar.IsBeingLifted, Is.False);
        Assert.That(sugar.RemainingPieces, Is.EqualTo(6));

        Assert.That(game.Steal(sugar), Is.EqualTo(HeistFailure.None));
        Assert.That(sugar.IsBeingLifted, Is.True);
        Assert.That(game.Steal(sugar), Is.EqualTo(HeistFailure.NotLiftable));
        Assert.That(game.GroundMoney.Amount, Is.Zero);

        Run(game, 5.0);
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(6m));
        Assert.That(game.Balance.Amount, Is.Zero);
        Assert.That(game.Loots, Is.Empty);

        game.Collect(100m);
        Assert.That(game.Balance.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void OnlyTreasureCanBeStolenBeforeFirstTheft()
    {
        _prices.Loots[0].BiteSeconds = 100;
        HeistGame game = Open(new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 6 });

        Run(game, 5.0);

        Assert.That(game.CanLift(game.Loots[0]), Is.False);
        Assert.That(game.Steal(game.Loots[0]), Is.EqualTo(HeistFailure.NotLiftable));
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
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        Run(game, 0.5);

        Assert.That(game.Loots.Where(loot => loot.IsBeingLifted).Select(loot => loot.Kind),
            Is.EqualTo(new[] { LootKind.Sugar, LootKind.Car }));
        Assert.That(game.Loots.Last().IsBeingLifted, Is.False);

        snapshot.Loots = new[] { snapshot.Loots[snapshot.Loots.Count - 1] };
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], 20).ToArray();
        HeistGame strong = HeistGame.Restore(_prices, new Random(1), snapshot);
        Run(strong, 0.5);
        Assert.That(strong.Loots[0].IsBeingLifted, Is.True);
    }

    [Test]
    public void NearestAntIsCalledFirst()
    {
        _prices.Tuning.StartingWorkerCount = 9;
        HeistLootSnapshot sugar = new() { Kind = LootKind.Sugar, RemainingPieces = 12 };
        HeistGame game = Open(sugar, sugar, Treasure(LootKind.Sugar, 12));

        for (int i = 0; i < 100 && game.Ants.Any(ant => ant.State != AntState.Biting); i++)
        {
            game.Advance(0.1);
        }

        // 12조각이 절반이 되게 해 진짜 장물을 드러낸다. 필요한 힘의 세 배를 부르므로 다섯 마리가 온다.
        _prices.Loots[0].Pieces = 24;
        _prices.Loots[0].BiteSeconds = 100;
        _prices.Tuning.LiftStrength = 1.21;
        game.Advance(0.01);
        Loot last = game.Loots[2];
        Assert.That(game.Steal(last), Is.EqualTo(HeistFailure.None));

        Assert.That(game.Ants.Where(ant => ant.LiftedLoot == last).Select(ant => ant.LastSpotIndex),
            Is.EquivalentTo(new[] { 2, 2, 2, 1, 1 }));
        Assert.That(game.Ants.Count(ant => ant.State == AntState.Biting), Is.EqualTo(4));
    }

    [Test]
    public void HeavierLootTakesLongerToLift()
    {
        HeistLootSnapshot sugar = Treasure(LootKind.Sugar, 1);
        HeistLootSnapshot car = Treasure(LootKind.Car, 1);
        sugar.IsMarked = true;
        car.IsMarked = true;
        HeistGame game = Open(sugar, car);

        game.Advance(0.1);

        Assert.That(game.Loots[0].LiftRemainingSeconds, Is.EqualTo(1.2 + (1 * 1.5 * 0.6)).Within(0.001));
        Assert.That(game.Loots[1].LiftRemainingSeconds, Is.EqualTo(1.2 + (1 * 1.5 * 3.5)).Within(0.001));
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
