using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 좁은 개미굴에 통째로 든 장물이 걸리고, 넓히면 들어가고, 걸린 동안에도 판이 막히지 않는지 확인한다.
public class HoleJamTests
{
    private const double StepSeconds = 0.05d;
    private const int AntCount = 30;

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    [Test]
    public void NarrowHoleJamsLootAndWideningLetsItIn()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        Loot loot = JamTreasure(heist);

        Assert.That(loot.RemainingPieces, Is.EqualTo(20));
        Assert.That(heist.Lift.HasLifted(LootKind.Donut), Is.False);
        Assert.That(heist.Ant.Ants.Any(ant => ant.State == AntState.Lifting), Is.False);

        decimal before = heist.Money.GroundMoney.Amount;
        Assert.That(heist.Shop.Buy(HeistPurchase.HoleWidth), Is.EqualTo(HeistFailure.None));
        Run(heist, LiftYard.SlipSeconds + 0.2d);

        Assert.That(heist.Loot.Loots.Contains(loot), Is.False);
        Assert.That(heist.Lift.HasLifted(LootKind.Donut), Is.True);
        Assert.That(heist.Money.GroundMoney.Amount - before,
            Is.EqualTo(20m * _prices.Loots[(int)LootKind.Donut].PiecePrice));
    }

    [Test]
    public void FirstSugarFitsFromStart()
    {
        CrewStats stats = new(_prices, new CrewLevels(_prices.Purchases),
            HeistTestPrices.CreateMarket(_prices, new Random(1)), new Random(1));

        Assert.That(stats.FitsHole(LootKind.Sugar), Is.True);
        Assert.That(stats.FitsHole(LootKind.Cheese), Is.True);
        Assert.That(stats.FitsHole(LootKind.Donut), Is.False);
    }

    // 걸린 장물이 있어도 개미는 다른 장물을 뜯어 굴에 넣는다.
    [Test]
    public void JammedLootDoesNotStopQueue()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        JamTreasure(heist);
        decimal before = heist.Money.GroundMoney.Amount;
        Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
        Run(heist, 15d);

        Assert.That(heist.Money.GroundMoney.Amount, Is.GreaterThan(before));
    }

    [Test]
    public void AutoLiftSkipsLootThatWouldJam()
    {
        HeistManager heist = CreateGame(LootKind.Donut, LootKind.Donut);
        Run(heist, 1.5d);

        Assert.That(heist.Lift.AutoLiftCount, Is.Zero);
        Assert.That(heist.Loot.Loots.Any(loot => loot.IsBeingLifted || loot.IsJammed), Is.False);
    }

    [Test]
    public void AttackSendsJammedLootBack()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        Loot loot = JamTreasure(heist);

        Assert.That(heist.Zone.AttackOwner(), Is.EqualTo(HeistFailure.None));
        Assert.That(loot.IsJammed, Is.False);
        Assert.That(loot.RemainingPieces, Is.EqualTo(20));

        Run(heist, TurfWar.FightSeconds + 3d);
        Assert.That(heist.Lift.Steal(loot), Is.EqualTo(HeistFailure.None));
    }

    // 껐다 켜면 제자리에 있고, 저절로 다시 들지 않는다. 조각과 돈은 그대로다.
    [Test]
    public void ReopenedRunKeepsJammedLootAtHome()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        JamTreasure(heist);
        HeistSnapshot snapshot = heist.CreateSnapshot();
        HeistManager reopened = HeistManager.Restore(_prices, new Random(1), snapshot);
        Loot loot = reopened.Loot.Loots.Single(other => other.Kind == LootKind.Donut);
        reopened.Lift.RequireBeat();
        Run(reopened, 2d);

        Assert.That(loot.RemainingPieces, Is.EqualTo(20));
        Assert.That(loot.IsJammed || loot.IsBeingLifted, Is.False);
        Assert.That(reopened.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(snapshot.GroundMoney.Amount));
    }

    // 달이 걸리면 더 벌 길이 없으므로, 돈이 모자라도 있는 돈으로 넓혀 끝낼 수 있다.
    [Test]
    public void JammedMoonNeverLocksRun()
    {
        HeistManager heist = CreateGame(LootKind.Moon);
        Loot moon = JamTreasure(heist);
        Assert.That(moon.IsJammed, Is.True);

        for (int i = 0; i < _prices.Purchases[HeistPurchase.HoleWidth].MaxCount; i++)
        {
            Assert.That(heist.Shop.Buy(HeistPurchase.HoleWidth), Is.EqualTo(HeistFailure.None));
        }

        Assert.That(heist.Money.Balance.Amount, Is.GreaterThanOrEqualTo(0m));
        Run(heist, LiftYard.SlipSeconds + 0.2d);
        Assert.That(heist.IsFinished, Is.True);
    }

    // 굴을 다 넓히기 전에는 돈이 있어도 달이 열리지 않아, 달이 걸리는 새 판이 없다.
    [Test]
    public void MoonOpensOnlyAfterHoleIsFullyWidened()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.Balance = new Money(10000000m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        for (int i = 0; i < _prices.Purchases[HeistPurchase.HoleWidth].MaxCount; i++)
        {
            Assert.That(heist.Loot.NeedsWiderHole(LootKind.Moon), Is.True);
            Assert.That(heist.Loot.UnlockNextLoot(), Is.EqualTo(HeistFailure.NotUnlocked));
            Assert.That(heist.Shop.Buy(HeistPurchase.HoleWidth), Is.EqualTo(HeistFailure.None));
        }

        Assert.That(heist.Loot.NeedsWiderHole(LootKind.Moon), Is.False);
        Assert.That(heist.Loot.UnlockNextLoot(), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Loot.UnlockedLoot, Is.EqualTo(LootKind.Moon));
    }

    private static Loot JamTreasure(HeistManager heist)
    {
        Loot loot = heist.Loot.Loots.Single(other => other.Kind != LootKind.Sugar);

        for (int i = 0; i < 1000 && !loot.IsKept; i++)
        {
            heist.Advance(StepSeconds);
        }

        HeistFailure failure = loot.Kind == LootKind.Moon ? heist.Lift.LiftMoon() : heist.Lift.Steal(loot);
        Assert.That(failure, Is.EqualTo(HeistFailure.None));

        for (int i = 0; i < 1000 && !loot.IsJammed; i++)
        {
            heist.Lift.AdvanceBeat(true);
            heist.Advance(StepSeconds);
        }

        Assert.That(loot.IsJammed, Is.True);

        return loot;
    }

    private static void Run(HeistManager heist, double seconds)
    {
        for (double elapsed = 0d; elapsed < seconds; elapsed += StepSeconds)
        {
            heist.Advance(StepSeconds);
        }
    }

    // 절반보다 적게 남아 바로 들 수 있는 장물 하나가 놓인 판이다. 개미굴은 한 번도 넓히지 않았다.
    private HeistManager CreateGame(LootKind kind, params LootKind[] liftedKinds)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = kind == LootKind.Moon ? 4 : 3;
        snapshot.Balance = new Money(1000m);
        snapshot.UnlockedLoot = kind;
        snapshot.LiftedKinds = liftedKinds;
        snapshot.Ants = Enumerable.Range(0, AntCount).Select(_ => new HeistAntSnapshot
        {
            Kind = ColonyAntKind.Worker,
            CarryCounts = new int[(int)LootKind.Moon]
        }).ToArray();
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = kind, RemainingPieces = 20, IsTreasure = kind != LootKind.Moon }
        };
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int>();
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        heist.Lift.RequireBeat();

        return heist;
    }
}
