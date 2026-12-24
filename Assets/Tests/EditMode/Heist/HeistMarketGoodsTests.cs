using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 암시장 물건마다 사면 달라지는 계산을 확인한다.
public class HeistMarketGoodsTests
{
    private HeistPriceTable _prices;
    private BlackMarket _market;
    private CrewStats _stats;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Loots[(int)LootKind.Sugar].PlaceCost = 0m; // 돈을 벌지 않고도 장물을 깔아 규칙만 본다
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
        _market = HeistTestPrices.CreateMarket(_prices, new Random(1));
        _stats = new CrewStats(_prices, new CrewLevels(_prices.Purchases), _market, new Random(1));
    }

    private HeistManager Open(Action<HeistSnapshot> change, params ShopItem[] items)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.CountsByItem = items.ToDictionary(item => item, _ => 1);
        change(snapshot);

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }

    private static HeistLootSnapshot CreateLoot(LootKind kind, int pieces, bool isGolden = false)
    {
        return new HeistLootSnapshot { Kind = kind, RemainingPieces = pieces, IsGolden = isGolden };
    }

    private static void RunUntil(HeistManager heist, Func<bool> isDone)
    {
        for (int i = 0; i < 3000 && !isDone(); i++)
        {
            heist.Advance(0.1);
        }

        Assert.That(isDone(), Is.True);
    }

    // 흥정을 다섯 번까지 팔던 때의 판이다.
    [Test]
    public void OldSaveCountsBargainOnlyUpToMax()
    {
        BlackMarket market = HeistTestPrices.CreateMarket(_prices, new Random(1));
        market.Restore(new HeistSnapshot { CountsByItem = new Dictionary<ShopItem, int> { [ShopItem.Bargain] = 5 } });

        Assert.That(market.GetCappedCount(ShopItem.Bargain), Is.EqualTo(2));
    }

    [Test]
    public void EveryAntWearsEachBoughtEquipment()
    {
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);
        ColonyAnt winged = new(ColonyAntKind.Winged, 0d);
        StageSpec stage = _prices.Stages[2];
        double walk = stage.WalkSeconds;

        for (int i = 0; i < 3; i++)
        {
            _market.Take(ShopCategory.Equipment);
        }

        double shoes = _prices.Tuning.WheelShoesWalkTimeRatio;
        double wings = _prices.Tuning.WingedWalkTimeRatio;

        Assert.That(_stats.HasBag, Is.True);
        Assert.That(_stats.CalculateTeethPace(2), Is.EqualTo(1d + _prices.Tuning.TeethPacePerBiter).Within(0.001));
        Assert.That(_stats.CalculateTeethPace(100), Is.EqualTo(_prices.Tuning.TeethPaceLimit));
        Assert.That(_stats.CalculateReturnSeconds(worker, stage), Is.EqualTo(walk * shoes).Within(0.001));
        Assert.That(_stats.CalculateReturnSeconds(winged, stage), Is.EqualTo(walk * wings * shoes).Within(0.001));
        Assert.That(
            _stats.CalculateCarrySeconds(winged, stage, _prices.Loots[0]), Is.EqualTo(walk * wings).Within(0.001));
    }

    [Test]
    public void SlotOpensOnlyWhenItsStageIsTaken()
    {
        Turf turf = new(_prices.Stages);
        BlackMarket market = new(_prices.ShopItems, turf, new Random(1));
        int bagStage = _prices.ShopItems.First(spec => spec.Item == ShopItem.LeatherBag).StageIndex;

        Assert.That(market.FindOffer(ShopCategory.Equipment), Is.Null);
        Assert.That(market.FindNextStageIndex(ShopCategory.Equipment), Is.EqualTo(bagStage));

        turf.Restore(bagStage);

        Assert.That(market.FindOffer(ShopCategory.Equipment), Is.EqualTo(ShopItem.LeatherBag));

        turf.Restore(_prices.Stages.Count - 1);

        while (market.FindOffer(ShopCategory.Equipment) != null)
        {
            market.Take(ShopCategory.Equipment);
        }

        Assert.That(market.FindNextStageIndex(ShopCategory.Equipment), Is.Null);
    }

    // 배낭을 메면 같은 자리에서 두 번 물고 한 번에 나른다. 싣는 동안에도 값이 사라지지 않는다.
    [Test]
    public void BagCarriesTwoBitesInOneTrip()
    {
        HeistManager heist = Open(
            snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Donut, 60) }, ShopItem.LeatherBag);

        RunUntil(heist, () => heist.Ant.Ants.Any(ant => ant.BagPieces > 0));
        ColonyAnt loaded = heist.Ant.Ants.First(ant => ant.BagPieces > 0);
        Assert.That(loaded.State, Is.EqualTo(AntState.Biting));
        Assert.That(heist.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(heist.Ant.Ants.Sum(ant => ant.LoadAmount)));

        RunUntil(heist, () => loaded.State == AntState.Carrying);
        Assert.That((loaded.CargoPieces, loaded.BagPieces), Is.EqualTo((2, 0)));
        Assert.That(loaded.CargoAmount, Is.EqualTo(2m * _prices.Loots[(int)LootKind.Donut].PiecePrice));
    }

    // 배낭에 한 입을 실은 채 장물이 없어져도 그 값이 갇히지 않는다.
    [Test]
    public void BagIsEmptiedWhenNothingIsLeftToBite()
    {
        HeistManager heist = Open(
            snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Sugar, 3) }, ShopItem.LeatherBag);

        RunUntil(heist, () => heist.Money.GroundMoney.Amount == 3m);
        Assert.That(heist.Ant.Ants.Sum(ant => ant.LoadAmount), Is.Zero);
    }

    // 두 번째 개미굴은 먼 장물의 길만 줄이고, 굴이 받는 속도는 그대로다.
    [Test]
    public void SecondHoleShortensOnlyFarTrips()
    {
        double rate = _stats.CalculateHoleRate(false);
        _market.Take(ShopCategory.Map);

        Assert.That(_stats.UsesSecondHole(LootKind.Donut), Is.False);
        Assert.That(_stats.UsesSecondHole(LootKind.Wine), Is.False);
        Assert.That(_stats.UsesSecondHole(LootKind.Watermelon), Is.True);
        Assert.That(_stats.UsesSecondHole(LootKind.CashBag), Is.True);
        Assert.That(_stats.CalculateHoleRate(false), Is.EqualTo(rate));

        HeistManager heist = Open(
            snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Watermelon, 400) }, ShopItem.SecondHole);
        RunUntil(heist, () => heist.Ant.Ants.Any(ant => ant.State == AntState.Carrying));
        ColonyAnt carrier = heist.Ant.Ants.First(ant => ant.State == AntState.Carrying);
        double plain = _stats.CalculateCarrySeconds(carrier, _prices.Stages[4], _prices.Loots[2]);

        Assert.That(carrier.IsBoundForSecondHole, Is.True);
        Assert.That(carrier.RemainingSeconds, Is.LessThanOrEqualTo(plain * _prices.Tuning.SecondHoleWalkRatio));
    }

    // 꿀단지개미는 두 번째 개미굴이 생기면 그리로 옮겨, 그 굴로 가는 짐만 받는다.
    [TestCase(false, false, true)]
    [TestCase(false, true, false)]
    [TestCase(true, false, false)]
    [TestCase(true, true, true)]
    public void HoneyPotReceivesOnlyAtItsHole(bool hasSecondHole, bool isBoundForSecondHole, bool isReceived)
    {
        CrewLevels levels = new(_prices.Purchases);
        levels.Restore(new Dictionary<HeistPurchase, int> { { HeistPurchase.HoneyPot, 1 } });

        if (hasSecondHole)
        {
            _market.Take(ShopCategory.Map);
        }

        HoleGate gate = new(new CrewStats(_prices, levels, _market, new Random(1)), _prices.Tuning);
        ColonyAnt ant = new(ColonyAntKind.Worker, 0d);
        typeof(ColonyAnt).GetProperty(nameof(ColonyAnt.IsBoundForSecondHole)).SetValue(ant, isBoundForSecondHole);
        gate.Add(ant);
        gate.Block(10d);
        gate.Advance(3d);
        gate.TakeTurn();

        Assert.That(ant.IsReceivedByHoneyPot, Is.EqualTo(isReceived));
    }

    // 꿀단지개미에게 짐을 맡긴 개미는 꿀을 얻어먹고 빨리 걷는다.
    [Test]
    public void HoneyMealSpeedsUpWalk()
    {
        double plain = MeasureWalk(false);
        double fed = MeasureWalk(true);

        Assert.That(plain / fed, Is.EqualTo(_prices.Tuning.HoneyMealSpeedRatio).Within(0.05));
    }

    private double MeasureWalk(bool isFed)
    {
        const double Step = 0.01;
        HeistManager heist = Open(snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Watermelon, 400) });
        ColonyAnt ant = heist.Ant.Ants[0];
        RunUntil(heist, () => ant.State == AntState.Carrying);
        ant.IsReceivedByHoneyPot = isFed;
        double before = ant.RemainingSeconds;
        heist.Advance(Step);

        return Step / (before - ant.RemainingSeconds);
    }

    // 꿀길은 함께 걷는 개미가 많을수록 빠르고, 미끄럼틀은 통째로 옮기는 시간만 줄인다.
    [Test]
    public void RoadFollowsCrowdAndSlideSpeedsUpLift()
    {
        double lift = _stats.CalculateLiftSeconds(_prices.Stages[3], _prices.Loots[2]);

        for (int i = 0; i < 3; i++)
        {
            _market.Take(ShopCategory.Map);
        }

        Assert.That(_stats.CalculateRoadPace(5), Is.GreaterThan(_stats.CalculateRoadPace(1)));
        Assert.That(_stats.CalculateRoadPace(1000), Is.EqualTo(_prices.Tuning.HoneyRoadPaceLimit));
        Assert.That(_stats.CalculateLiftSeconds(_prices.Stages[3], _prices.Loots[2]), Is.LessThan(lift));
    }

    [Test]
    public void LedgerPlacesOneLootAndPickedMoneyRepaysFirst()
    {
        HeistManager heist = Open(
            snapshot =>
            {
                snapshot.Balance = new Money(50m);
                snapshot.GroundMoney = new Money(300m);
            },
            ShopItem.Ledger);

        Assert.That(heist.Loot.PlaceLoot(LootKind.Watermelon), Is.EqualTo(HeistFailure.None));
        Assert.That((heist.Money.Balance.Amount, heist.Money.Debt.Amount), Is.EqualTo((50m, 270m)));

        heist.Advance(0.2);
        Assert.That(heist.Loot.PlaceLoot(LootKind.Watermelon), Is.EqualTo(HeistFailure.NotEnoughMoney));

        Assert.That(heist.Money.Collect(150m), Is.EqualTo(150m));
        Assert.That((heist.Money.Balance.Amount, heist.Money.Debt.Amount), Is.EqualTo((50m, 120m)));

        heist.Money.Collect(150m);
        Assert.That((heist.Money.Balance.Amount, heist.Money.Debt.Amount), Is.EqualTo((80m, 0m)));
        Assert.That(heist.Loot.CanPlaceOnCredit(LootKind.Watermelon), Is.True);
    }

    [Test]
    public void ErrandAndMissingLedgerNeverBorrow()
    {
        HeistManager errand = Open(
            snapshot =>
            {
                snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.Errand, 1 } };
                snapshot.ErrandLoot = LootKind.Car;
            },
            ShopItem.Ledger);
        errand.Advance(0.1);

        Assert.That(errand.Money.Debt.Amount, Is.Zero);
        Assert.That(errand.Loot.Loots.Count, Is.EqualTo(1));
        Assert.That(Open(_ => { }).Loot.PlaceLoot(LootKind.Car), Is.EqualTo(HeistFailure.NotEnoughMoney));
    }

    [Test]
    public void SecondTheftMakesNextLootGoldenOnce()
    {
        HeistManager heist = Open(
            snapshot =>
            {
                snapshot.Loots = Array.Empty<HeistLootSnapshot>();
                snapshot.LiftedKinds = new[] { LootKind.Sugar };
            },
            ShopItem.GoldenOrder);
        List<bool> golden = new();

        for (int i = 0; i < 8; i++)
        {
            Assert.That(heist.Loot.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
            golden.Add(heist.Loot.Loots[0].IsGolden);
            RunUntil(heist, () => heist.Loot.Loots.Count == 0);
        }

        Assert.That(golden, Is.EqualTo(new[] { false, false, true, false, true, false, true, false }));
    }

    [Test]
    public void GoldenLootPaysTripleForPieceAndWhole()
    {
        HeistManager heist = Open(snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Sugar, 1, true) });
        RunUntil(heist, () => heist.Money.GroundMoney.Amount > 0m);
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(3m));

        LootTable table = new(_prices.Loots, new Random(1));
        table.Place(LootKind.Car, true);
        Assert.That(_stats.CalculatePiecePrice(table.Loots[0], _prices.Loots[3]), Is.EqualTo(45m));
    }
}
