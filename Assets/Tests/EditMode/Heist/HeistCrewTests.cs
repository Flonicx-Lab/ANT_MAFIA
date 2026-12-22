using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 심부름꾼과 부두목이 손을 대신하면서도 유저를 앞서지 않는지 확인한다.
public class HeistCrewTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
    }

    private HeistGame Open(LootKind unlockedLoot, params HeistPurchase[] staff)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = unlockedLoot;
        snapshot.Balance = new Money(100_000m);
        snapshot.CountsByPurchase = staff.ToDictionary(purchase => purchase, _ => 1);

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }

    [TestCase(LootKind.Donut, LootKind.Donut)]
    [TestCase(LootKind.Moon, null)]
    public void BoughtErrandPlacesNewestLootExceptMoon(LootKind unlocked, LootKind? expected)
    {
        HeistGame game = Open(unlocked);

        Assert.That(game.Buy(HeistPurchase.Errand), Is.EqualTo(HeistFailure.None));
        Assert.That(game.ErrandLoot, Is.EqualTo(expected));
    }

    [Test]
    public void ErrandOrderCyclesThroughOpenedLootsAndRest()
    {
        HeistGame game = Open(LootKind.Watermelon, HeistPurchase.Errand);
        List<LootKind?> orders = new();

        for (int i = 0; i < 5; i++)
        {
            game.SelectNextErrandLoot();
            orders.Add(game.ErrandLoot);
        }

        Assert.That(orders, Is.EqualTo(
            new LootKind?[] { LootKind.Sugar, LootKind.Donut, LootKind.Watermelon, null, LootKind.Sugar }));
    }

    [Test]
    public void ErrandNeverSelectsMoon()
    {
        HeistGame game = Open(LootKind.Moon, HeistPurchase.Errand);
        game.SelectErrandLoot(LootKind.Car);
        game.SelectNextErrandLoot();

        Assert.That(game.ErrandLoot, Is.Null);
    }

    [Test]
    public void HandPlacesRightAfterErrandAndKeepsItsOwnInterval()
    {
        HeistGame game = Open(LootKind.Donut, HeistPurchase.Errand);
        game.SelectErrandLoot(LootKind.Sugar);
        game.Advance(0.01);

        Assert.That(game.ErrandPlacedCount, Is.EqualTo(1));
        Assert.That(game.PlaceLoot(LootKind.Donut), Is.EqualTo(HeistFailure.None));
        Assert.That(game.PlaceLoot(LootKind.Donut), Is.EqualTo(HeistFailure.PlacingTooSoon));
    }

    [Test]
    public void HeldHandTakesEveryTurnBeforeErrand()
    {
        HeistGame game = Open(LootKind.Donut, HeistPurchase.Errand);
        game.SelectErrandLoot(LootKind.Sugar);
        game.PlaceLoot(LootKind.Donut);

        for (int i = 0; i < 30; i++)
        {
            game.PlaceLoot(LootKind.Donut);
            game.Advance(0.02);
        }

        Assert.That(game.ErrandPlacedCount, Is.Zero);

        game.Advance(0.2);
        game.Advance(0.2);
        Assert.That(game.ErrandPlacedCount, Is.GreaterThan(0));
    }

    [Test]
    public void BossMakesEveryAntStronger()
    {
        ColonyAnt ant = new(ColonyAntKind.Worker, 0d);
        BlackMarket market = new(_prices.ShopItems, new Random(1));
        CrewLevels levels = new(_prices.Purchases);
        CrewStats stats = new(_prices, levels, market, new Random(1));
        double strength = stats.CalculateLiftStrength(ant);

        levels.Add(HeistPurchase.Boss);

        Assert.That(stats.CalculateLiftStrength(ant), Is.EqualTo(strength * CrewStats.BossLiftRatio));
    }

    [Test]
    public void OnlyUnpressedLiftsCountForBoss()
    {
        _prices.Tuning.BossDelaySeconds = 0.2;
        HeistSnapshot snapshot = Open(LootKind.Sugar).CreateSnapshot();
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 1, IsTreasure = true }
        };
        HeistGame stolen = HeistGame.Restore(_prices, new Random(1), snapshot);
        stolen.Advance(0.01);
        stolen.Steal(stolen.Loots[0]);
        stolen.Advance(0.01);

        Assert.That(stolen.Loots[0].IsBeingLifted, Is.True);
        Assert.That(stolen.AutoLiftCount, Is.Zero);

        snapshot.LiftedKinds = new[] { LootKind.Sugar };
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        for (int i = 0; i < 40 && game.AutoLiftCount == 0; i++)
        {
            game.Advance(0.01);
        }

        Assert.That(game.AutoLiftCount, Is.EqualTo(1));
    }
}
