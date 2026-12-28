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

    // 무는 자리가 늘 모자라 심부름꾼이 쉬는 시간 말고는 기다리지 않는 판이다.
    private HeistManager OpenCrowded(int errandLevel)
    {
        HeistSnapshot snapshot = Open(LootKind.Donut, HeistPurchase.Errand).CreateSnapshot();
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.Errand, errandLevel } };
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], 200).ToArray();
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        heist.Loot.SelectErrandLoot(LootKind.Sugar);

        return heist;
    }

    private HeistManager Open(LootKind unlockedLoot, params HeistPurchase[] staff)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = unlockedLoot;
        snapshot.Balance = new Money(100_000m);
        snapshot.CountsByPurchase = staff.ToDictionary(purchase => purchase, _ => 1);

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }

    [TestCase(LootKind.Donut, LootKind.Donut)]
    [TestCase(LootKind.Moon, null)]
    public void BoughtErrandPlacesNewestLootExceptMoon(LootKind unlocked, LootKind? expected)
    {
        HeistManager heist = Open(unlocked);

        Assert.That(heist.Shop.Buy(HeistPurchase.Errand), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Loot.ErrandLoot, Is.EqualTo(expected));
    }

    [Test]
    public void ErrandOrderCyclesThroughOpenedLootsAndRest()
    {
        HeistManager heist = Open(LootKind.Watermelon, HeistPurchase.Errand);
        List<LootKind?> orders = new();

        for (int i = 0; i < 5; i++)
        {
            heist.Loot.SelectNextErrandLoot();
            orders.Add(heist.Loot.ErrandLoot);
        }

        Assert.That(orders, Is.EqualTo(
            new LootKind?[] { LootKind.Sugar, LootKind.Donut, LootKind.Watermelon, null, LootKind.Sugar }));
    }

    [Test]
    public void ErrandNeverSelectsMoon()
    {
        HeistManager heist = Open(LootKind.Moon, HeistPurchase.Errand);
        heist.Loot.SelectErrandLoot(LootKind.Car);
        heist.Loot.SelectNextErrandLoot();

        Assert.That(heist.Loot.ErrandLoot, Is.Null);
    }

    [Test]
    public void HandPlacesRightAfterErrandAndKeepsItsOwnInterval()
    {
        HeistManager heist = OpenCrowded(1);
        heist.Advance(0.01);

        Assert.That(heist.Loot.ErrandPlacedCount, Is.EqualTo(1));
        Assert.That(heist.Loot.PlaceLoot(LootKind.Donut), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Loot.PlaceLoot(LootKind.Donut), Is.EqualTo(HeistFailure.PlacingTooSoon));
    }

    [Test]
    public void HeldHandTakesEveryTurnBeforeErrand()
    {
        HeistManager heist = OpenCrowded(1);
        heist.Loot.PlaceLoot(LootKind.Donut);

        for (int i = 0; i < 30; i++)
        {
            heist.Loot.PlaceLoot(LootKind.Donut);
            heist.Advance(0.02);
        }

        Assert.That(heist.Loot.ErrandPlacedCount, Is.Zero);

        heist.Advance(0.2);
        heist.Advance(0.2);
        Assert.That(heist.Loot.ErrandPlacedCount, Is.GreaterThan(0));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(9)] // 옛 저장의 단계가 더 높아도 마지막 단계로 일한다
    public void ErrandPlacesOneThenRestsForItsLevel(int level)
    {
        double[] rests = _prices.Tuning.ErrandRestSeconds;
        double rest = rests[Math.Min(level, rests.Length) - 1];
        HeistManager heist = OpenCrowded(level);
        heist.Advance(0.01);

        Assert.That(heist.Loot.ErrandPlacedCount, Is.EqualTo(1));

        for (double waited = 0.1; waited < rest - 0.05; waited += 0.1)
        {
            heist.Advance(0.1);
        }

        Assert.That(heist.Loot.ErrandPlacedCount, Is.EqualTo(1));

        heist.Advance(0.1);
        heist.Advance(0.1);
        Assert.That(heist.Loot.ErrandPlacedCount, Is.EqualTo(2));
    }

    [Test]
    public void RaisingErrandKeepsChosenLoot()
    {
        HeistManager heist = Open(LootKind.Watermelon, HeistPurchase.Errand);
        heist.Loot.SelectErrandLoot(LootKind.Sugar);
        heist.Shop.Buy(HeistPurchase.Errand);

        Assert.That(heist.Loot.ErrandLoot, Is.EqualTo(LootKind.Sugar));
    }

    [Test]
    public void BossMakesEveryAntStronger()
    {
        ColonyAnt ant = new(ColonyAntKind.Worker, 0d);
        BlackMarket market = HeistTestPrices.CreateMarket(_prices, new Random(1));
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
        HeistManager stolen = HeistManager.Restore(_prices, new Random(1), snapshot);
        stolen.Advance(0.01);
        stolen.Lift.Steal(stolen.Loot.Loots[0]);
        stolen.Advance(0.01);

        Assert.That(stolen.Loot.Loots[0].IsBeingLifted, Is.True);
        Assert.That(stolen.Lift.AutoLiftCount, Is.Zero);

        snapshot.LiftedKinds = new[] { LootKind.Sugar };
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        for (int i = 0; i < 40 && heist.Lift.AutoLiftCount == 0; i++)
        {
            heist.Advance(0.01);
        }

        Assert.That(heist.Lift.AutoLiftCount, Is.EqualTo(1));
    }
}
