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

    private HeistGame Open(LootKind unlocked, int antCount, params HeistLootSnapshot[] loots)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = (int)unlocked;
        snapshot.UnlockedLoot = unlocked;
        snapshot.Balance = new Money(10000m);
        snapshot.OpenedSideLoots = SideLoot.Kinds.Where(kind => SideLoot.GetHome(kind) <= unlocked).ToArray();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], antCount).ToArray();
        snapshot.Loots = loots;
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { [HeistPurchase.HoleWidth] = 4 };

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }

    private static void Run(HeistGame game, double seconds)
    {
        for (int i = 0; i < seconds * 10; i++)
        {
            game.Advance(0.1);
        }
    }

    [Test]
    public void OpensForMoneyAfterItsHomeLootAndPlacesFirstOneFree()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Balance = new Money(8m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        Assert.That(game.PlaceLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(game.OpenSideLoot(LootKind.Wine), Is.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(game.OpenSideLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.None));
        Assert.That(game.Balance.Amount, Is.Zero);
        Assert.That(game.Loots.Count(loot => loot.Kind == LootKind.Cheese), Is.EqualTo(1));
        Assert.That(game.OpenSideLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.MaxReached));
    }

    [Test]
    public void OnlyOneOfEachKindStands()
    {
        HeistGame game = Open(LootKind.Donut, 2, Whole(LootKind.Wine, 60));

        Assert.That(game.PlaceLoot(LootKind.Wine), Is.EqualTo(HeistFailure.AlreadyPlaced));
        Assert.That(game.PlaceLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void AntsWalkFasterOnlyTowardLootNearCheese()
    {
        HeistGame near = Open(LootKind.Sugar, 1, Whole(LootKind.Sugar, 12), Whole(LootKind.Cheese, 24));
        HeistGame far = Open(LootKind.Sugar, 1, Whole(LootKind.Sugar, 12), Whole(LootKind.Cheese, 24));
        far.Loots[1].StandAt(50d, 0d);
        double before = near.Ants[0].RemainingSeconds;

        near.Advance(0.1);
        far.Advance(0.1);

        Assert.That(before - near.Ants[0].RemainingSeconds, Is.EqualTo(0.16).Within(0.0001));
        Assert.That(before - far.Ants[0].RemainingSeconds, Is.EqualTo(0.1).Within(0.0001));
    }

    [Test]
    public void WineIsNeverBittenAndIsLiftedOnceAntsGather()
    {
        HeistGame few = Open(LootKind.Donut, 23, Whole(LootKind.Wine, 60));
        HeistGame enough = Open(LootKind.Donut, 24, Whole(LootKind.Wine, 60));

        Run(few, 20d);
        Run(enough, 20d);

        Loot wine = few.Loots.Single(loot => loot.Kind == LootKind.Wine);
        Assert.That(wine.RemainingPieces, Is.EqualTo(60));
        Assert.That(few.HasLifted(LootKind.Wine), Is.False);
        Assert.That(enough.HasLifted(LootKind.Wine), Is.True);
        Assert.That(enough.GroundMoney.Amount, Is.EqualTo(240m));
    }

    [Test]
    public void RunLeftWithOnlyUnliftableWineGetsSugar()
    {
        HeistSnapshot snapshot = Open(LootKind.Donut, 2, Whole(LootKind.Wine, 60)).CreateSnapshot();
        snapshot.Balance = new Money(0m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        game.Advance(0.1);

        Assert.That(game.Loots.Count(loot => loot.Kind == LootKind.Sugar), Is.EqualTo(1));
    }

    [Test]
    public void HoneyFlowsOnlyAfterBiteAndDries()
    {
        HeistGame game = Open(LootKind.Watermelon, 2, Whole(LootKind.Hive, 240));
        Assert.That(game.Aura.HoneySource, Is.Null);

        for (int i = 0; i < 200 && game.Aura.HoneySource == null; i++)
        {
            game.Advance(0.1);
        }

        Assert.That(game.Aura.HoneySource, Is.Not.Null);
        Assert.That(game.Ants.Any(ant => ant.IsHoneyed && ant.State == AntState.Carrying), Is.True);

        game.Aura.Advance(8d);
        Assert.That(game.Aura.HoneySource, Is.Null);
    }

    [Test]
    public void CashBagPaysAllAtOnceWhenLockBreaks()
    {
        HeistGame game = Open(LootKind.Car, 6, Whole(LootKind.CashBag, 7));
        Loot bag = game.Loots[0];

        while (bag.RemainingPieces > 0)
        {
            Assert.That(game.GroundMoney.Amount, Is.Zero);
            game.Advance(0.1);
        }

        Assert.That(game.GroundMoney.Amount, Is.EqualTo(7200m));
        Assert.That(bag.PaidAmount, Is.EqualTo(7200m));
        Assert.That(game.HasLifted(LootKind.CashBag), Is.True);
        Assert.That(game.Ants.All(ant => ant.CargoAmount == 0m), Is.True);

        Run(game, 10d);
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(7200m));
        Assert.That(game.Loots.Any(loot => loot.Kind == LootKind.CashBag), Is.False);
    }

    [Test]
    public void CardsLeaveSealedLootAlone()
    {
        HeistGame game = Open(LootKind.Car, 2, Whole(LootKind.CashBag, 600), Whole(LootKind.Wine, 60));

        Assert.That(game.Cards.Actives.CanTrigger(CardKind.AllOut), Is.False);

        game.Cards.Loadout.Add(CardKind.Raid);
        game.Cards.Loadout.Add(CardKind.AntRain);
        Run(game, 11d);

        Assert.That(game.Loots.Single(loot => loot.Kind == LootKind.Wine).RemainingPieces, Is.EqualTo(60));
        Assert.That(game.Cards.Skills.FlyingAmount + game.GroundMoney.Amount, Is.Zero);
    }

    [Test]
    public void CheeseStaysUntilHalfEvenAfterHomeTheft()
    {
        HeistSnapshot snapshot = Open(LootKind.Donut, 20, Whole(LootKind.Cheese, 24)).CreateSnapshot();
        snapshot.LiftedKinds = new List<LootKind> { LootKind.Sugar };
        HeistGame whole = HeistGame.Restore(_prices, new Random(1), snapshot);
        snapshot.Loots = new[] { Whole(LootKind.Cheese, 12) };
        HeistGame half = HeistGame.Restore(_prices, new Random(1), snapshot);

        Assert.That(whole.CanLift(whole.Loots[0]), Is.False);
        Assert.That(half.CanLift(half.Loots[0]), Is.True);
    }

    [Test]
    public void ErrandSkipsOpenedSideLoots()
    {
        HeistGame game = Open(LootKind.Donut, 2);
        List<LootKind?> orders = new();

        for (int i = 0; i < 4; i++)
        {
            game.SelectNextErrandLoot();
            orders.Add(game.ErrandLoot);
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

        Assert.That(HeistGame.Restore(_prices, new Random(1), snapshot).ErrandLoot, Is.EqualTo(expected));
    }

    [Test]
    public void PlayerWhoUsesSideLootsStillSellsMoon([Range(1, 8)] int seed)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistGame game = new(prices, new Random(seed));
        double? seconds = new HeistAutoPlayer(prices, game, HeistPlayStyle.UsesSideLoots).Play(1800d);
        TestContext.WriteLine($"특수한 물건까지 {seconds}, 훔친 것 "
            + string.Join(" ", SideLoot.Kinds.Where(game.HasLifted)));

        Assert.That(seconds, Is.Not.Null);
    }
}
