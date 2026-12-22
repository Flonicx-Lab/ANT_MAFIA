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
    }

    private HeistGame CreateGame() => new(_prices, new Random(1));

    private static void Run(HeistGame game, double seconds)
    {
        for (int i = 0; i < seconds * 10; i++)
        {
            game.Advance(0.1);
        }
    }

    // 손으로 줍기만 하면서 잔액을 모은다.
    private static void Earn(HeistGame game, decimal amount)
    {
        for (int i = 0; i < 100000 && game.Balance.Amount < amount; i++)
        {
            game.Advance(0.1);
            game.Collect(game.GroundMoney.Amount);

            if (game.Loots.Count == 0)
            {
                game.PlaceLoot(LootKind.Sugar);
            }
        }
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

        Run(game, 4.0);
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
    public void WorkerTakesNearestLootAndOthersTakeRearLoot()
    {
        LootTable table = new(_prices.Loots);
        table.Place(LootKind.Sugar);
        table.Place(LootKind.Donut);
        Loot near = table.Loots[0];
        Loot far = table.Loots[1];

        Assert.That(table.FindBiteTarget(ColonyAntKind.Worker, _ => true), Is.SameAs(near));
        Assert.That(table.FindBiteTarget(ColonyAntKind.Worker, loot => loot != near), Is.SameAs(far));
        Assert.That(table.FindBiteTarget(ColonyAntKind.Soldier, _ => true), Is.SameAs(far));
        Assert.That(table.FindBiteTarget(ColonyAntKind.Winged, _ => true), Is.SameAs(far));
    }

    [Test]
    public void NewLootTakesSmallestEmptySpot()
    {
        LootTable table = new(_prices.Loots);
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
    public void LootIsPlacedByItselfOnlyWithErrand()
    {
        _prices.Purchases[HeistPurchase.Errand].FirstCost = 0m;
        _prices.Purchases[HeistPurchase.Errand].StageIndex = 0;
        HeistGame game = CreateGame();
        game.SelectErrandLoot(LootKind.Sugar);

        Run(game, 1.0);
        Assert.That(game.Loots.Count, Is.EqualTo(1));

        game.Buy(HeistPurchase.Errand);
        Run(game, 3.0);
        Assert.That(game.FreeCells, Is.Zero);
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
    public void RallyNeedsEnoughStrengthAndPaysWholeAtHole()
    {
        _prices.Loots[0].Pieces = 4;
        HeistGame game = CreateGame();
        Loot sugar = game.Loots[0];
        _prices.Tuning.LiftStrength = 1;
        Assert.That(game.Rally(sugar), Is.EqualTo(HeistFailure.NotLiftable));

        _prices.Tuning.LiftStrength = 1.6;
        Run(game, 2.0);
        _prices.Tuning.LiftStrength = 2;

        Assert.That(game.Rally(sugar), Is.EqualTo(HeistFailure.None));
        Assert.That(game.Ants.Count(ant => ant.State == AntState.Lifting), Is.EqualTo(2));
        Assert.That(game.Balance.Amount, Is.Zero);

        Run(game, 5.0);
        Assert.That(game.Balance.Amount, Is.EqualTo(4m));
        Assert.That(game.Loots, Is.Empty);
    }

    [Test]
    public void RuleSlotDrawsAmongRemainingRules()
    {
        HeistGame game = CreateGame();
        ShopItem first = game.Market.FindOffer(ShopCategory.Rule).Value;
        int bargainCount = 0;

        while (game.Market.FindOffer(ShopCategory.Rule) is ShopItem offer)
        {
            bargainCount += offer == ShopItem.Bargain ? 1 : 0;
            game.Market.Take(ShopCategory.Rule);
        }

        Assert.That(bargainCount, Is.EqualTo(5));
        Assert.That(Enumerable.Range(0, 40).Select(seed => new BlackMarket(_prices.ShopItems, new Random(seed))
            .FindOffer(ShopCategory.Rule)).Distinct().Count(), Is.GreaterThan(1), $"첫 진열 {first}");
    }

    [Test]
    public void EquipmentAndMapFollowFixedOrder()
    {
        BlackMarket market = CreateGame().Market;

        market.Take(ShopCategory.Equipment);
        market.Take(ShopCategory.Equipment);

        Assert.That(market.HasEquipment(ColonyAntKind.Worker, ShopItem.LeatherBag), Is.True);
        Assert.That(market.HasEquipment(ColonyAntKind.Soldier, ShopItem.SteelTeeth), Is.True);
        Assert.That(market.FindOffer(ShopCategory.Equipment), Is.EqualTo(ShopItem.WheelShoes));
        Assert.That(market.FindOffer(ShopCategory.Map), Is.EqualTo(ShopItem.HoneyRoad));
    }
}
