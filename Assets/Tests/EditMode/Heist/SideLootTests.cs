using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 구역마다 더 있는 네 물건이 저마다의 방법으로만 돈이 되는지 확인한다.
public class SideLootTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    private static HeistLootSnapshot Whole(LootKind kind, int pieces)
    {
        return new HeistLootSnapshot { Kind = kind, RemainingPieces = pieces };
    }

    private HeistManager Open(LootKind unlocked, int antCount, params HeistLootSnapshot[] loots)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = (int)unlocked;
        snapshot.UnlockedLoot = unlocked;
        snapshot.Balance = new Money(10000m);
        snapshot.OpenedSideLoots = SideLoot.Kinds.Where(kind => SideLoot.GetHome(kind) <= unlocked).ToArray();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], antCount).ToArray();
        snapshot.Loots = loots;
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { [HeistPurchase.HoleWidth] = 4 };

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }

    private static void Run(HeistManager heist, double seconds)
    {
        for (int i = 0; i < seconds * 10; i++)
        {
            heist.Advance(0.1);
        }
    }

    [Test]
    public void OpensForMoneyAfterItsHomeLootAndPlacesFirstOneFree()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Balance = new Money(8m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        Assert.That(heist.Loot.PlaceLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(heist.Loot.OpenSideLoot(LootKind.Wine), Is.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(heist.Loot.OpenSideLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Money.Balance.Amount, Is.Zero);
        Assert.That(heist.Loot.Loots.Count(loot => loot.Kind == LootKind.Cheese), Is.EqualTo(1));
        Assert.That(heist.Loot.OpenSideLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.MaxReached));
    }

    [Test]
    public void OnlyOneOfEachKindStands()
    {
        HeistManager heist = Open(LootKind.Donut, 2, Whole(LootKind.Wine, 60));

        Assert.That(heist.Loot.PlaceLoot(LootKind.Wine), Is.EqualTo(HeistFailure.AlreadyPlaced));
        Assert.That(heist.Loot.PlaceLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void AntsWalkFasterOnlyTowardLootNearCheese()
    {
        HeistManager near = Open(LootKind.Sugar, 1, Whole(LootKind.Sugar, 12), Whole(LootKind.Cheese, 24));
        HeistManager far = Open(LootKind.Sugar, 1, Whole(LootKind.Sugar, 12), Whole(LootKind.Cheese, 24));
        far.Loot.Loots[1].StandAt(50d, 0d);
        double before = near.Ant.Ants[0].RemainingSeconds;

        near.Advance(0.1);
        far.Advance(0.1);

        Assert.That(before - near.Ant.Ants[0].RemainingSeconds, Is.EqualTo(0.16).Within(0.0001));
        Assert.That(before - far.Ant.Ants[0].RemainingSeconds, Is.EqualTo(0.1).Within(0.0001));
    }

    [Test]
    public void WineIsNeverBittenAndIsLiftedOnceAntsGather()
    {
        HeistManager few = Open(LootKind.Donut, 14, Whole(LootKind.Wine, 60));
        HeistManager enough = Open(LootKind.Donut, 15, Whole(LootKind.Wine, 60));

        Run(few, 20d);
        Run(enough, 20d);

        Loot wine = few.Loot.Loots.Single(loot => loot.Kind == LootKind.Wine);
        Assert.That(wine.RemainingPieces, Is.EqualTo(60));
        Assert.That(few.Lift.HasLifted(LootKind.Wine), Is.False);
        Assert.That(enough.Lift.HasLifted(LootKind.Wine), Is.True);
        Assert.That(enough.Money.GroundMoney.Amount, Is.EqualTo(150m));
    }

    [Test]
    public void RunLeftWithOnlyUnliftableWineGetsSugar()
    {
        HeistSnapshot snapshot = Open(LootKind.Donut, 2, Whole(LootKind.Wine, 60)).CreateSnapshot();
        snapshot.Balance = new Money(0m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        heist.Advance(0.1);

        Assert.That(heist.Loot.Loots.Count(loot => loot.Kind == LootKind.Sugar), Is.EqualTo(1));
    }

    [Test]
    public void HoneyFlowsOnlyAfterBiteAndDries()
    {
        HeistManager heist = Open(LootKind.Watermelon, 2, Whole(LootKind.Hive, 240));
        Assert.That(heist.Ant.Aura.HoneySource, Is.Null);

        for (int i = 0; i < 200 && heist.Ant.Aura.HoneySource == null; i++)
        {
            heist.Advance(0.1);
        }

        Assert.That(heist.Ant.Aura.HoneySource, Is.Not.Null);
        Assert.That(heist.Ant.Ants.Any(ant => ant.IsHoneyed && ant.State == AntState.Carrying), Is.True);

        heist.Ant.Aura.Advance(8d);
        Assert.That(heist.Ant.Aura.HoneySource, Is.Null);
    }

    [Test]
    public void CashBagPaysAllAtOnceWhenLockBreaks()
    {
        HeistManager heist = Open(LootKind.Car, 6, Whole(LootKind.CashBag, 7));
        Loot bag = heist.Loot.Loots[0];

        while (bag.RemainingPieces > 0)
        {
            Assert.That(heist.Money.GroundMoney.Amount, Is.Zero);
            heist.Advance(0.1);
        }

        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(7200m));
        Assert.That(bag.PaidAmount, Is.EqualTo(7200m));
        Assert.That(heist.Lift.HasLifted(LootKind.CashBag), Is.True);
        Assert.That(heist.Ant.Ants.All(ant => ant.CargoAmount == 0m), Is.True);

        Run(heist, 10d);
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(7200m));
        Assert.That(heist.Loot.Loots.Any(loot => loot.Kind == LootKind.CashBag), Is.False);
    }

    [Test]
    public void CardsLeaveSealedLootAlone()
    {
        HeistManager heist = Open(LootKind.Car, 2, Whole(LootKind.CashBag, 600), Whole(LootKind.Wine, 60));

        Assert.That(heist.Card.Actives.CanTrigger(CardKind.AllOut), Is.False);

        heist.Card.Loadout.Add(CardKind.Raid);
        heist.Card.Loadout.Add(CardKind.AntRain);
        Run(heist, 11d);

        Assert.That(heist.Loot.Loots.Single(loot => loot.Kind == LootKind.Wine).RemainingPieces, Is.EqualTo(60));
        Assert.That(heist.Card.Skills.FlyingAmount + heist.Money.GroundMoney.Amount, Is.Zero);
    }

    [Test]
    public void CheeseStaysUntilHalfEvenAfterHomeTheft()
    {
        HeistSnapshot snapshot = Open(LootKind.Donut, 20, Whole(LootKind.Cheese, 24)).CreateSnapshot();
        snapshot.LiftedKinds = new List<LootKind> { LootKind.Sugar };
        HeistManager whole = HeistManager.Restore(_prices, new Random(1), snapshot);
        snapshot.Loots = new[] { Whole(LootKind.Cheese, 12) };
        HeistManager half = HeistManager.Restore(_prices, new Random(1), snapshot);

        Assert.That(whole.Lift.CanLift(whole.Loot.Loots[0]), Is.False);
        Assert.That(half.Lift.CanLift(half.Loot.Loots[0]), Is.True);
    }

    [Test]
    public void ErrandSkipsOpenedSideLoots()
    {
        HeistManager heist = Open(LootKind.Donut, 2);
        List<LootKind?> orders = new();

        for (int i = 0; i < 4; i++)
        {
            heist.Loot.SelectNextErrandLoot();
            orders.Add(heist.Loot.ErrandLoot);
        }

        Assert.That(orders, Is.EqualTo(
            new LootKind?[] { LootKind.Sugar, LootKind.Donut, null, LootKind.Sugar }));
    }

    [TestCase(LootKind.Cheese, LootKind.Donut)]
    [TestCase(LootKind.CashBag, LootKind.Donut)]
    [TestCase(LootKind.Sugar, LootKind.Sugar)]
    [TestCase(null, null)]
    public void RestoredErrandTradesSideLootForNewestOriginal(LootKind? saved, LootKind? expected)
    {
        HeistSnapshot snapshot = Open(LootKind.Donut, 2).CreateSnapshot();
        snapshot.ErrandLoot = saved;

        Assert.That(HeistManager.Restore(_prices, new Random(1), snapshot).Loot.ErrandLoot, Is.EqualTo(expected));
    }

    [Test]
    public void PlayerWhoUsesSideLootsStillSellsMoon([Range(1, 8)] int seed)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistManager heist = new(prices, new Random(seed));
        double? seconds = new HeistAutoPlayer(prices, heist, HeistPlayStyle.UsesSideLoots).Play(1800d);
        TestContext.WriteLine($"특수한 물건까지 {seconds}, 훔친 것 "
            + string.Join(" ", SideLoot.Kinds.Where(heist.Lift.HasLifted)));

        Assert.That(seconds, Is.Not.Null);
    }
}
