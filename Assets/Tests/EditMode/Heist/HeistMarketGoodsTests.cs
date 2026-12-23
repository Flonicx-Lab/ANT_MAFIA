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

    private HeistGame Open(Action<HeistSnapshot> change, params ShopItem[] items)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.CountsByItem = items.ToDictionary(item => item, _ => 1);
        change(snapshot);

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }

    private static HeistLootSnapshot CreateLoot(LootKind kind, int pieces, bool isGolden = false)
    {
        return new HeistLootSnapshot { Kind = kind, RemainingPieces = pieces, IsGolden = isGolden };
    }

    private static void RunUntil(HeistGame game, Func<bool> isDone)
    {
        for (int i = 0; i < 3000 && !isDone(); i++)
        {
            game.Advance(0.1);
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
        ColonyAnt soldier = new(ColonyAntKind.Soldier, 0d);
        ColonyAnt winged = new(ColonyAntKind.Winged, 0d);
        StageSpec stage = _prices.Stages[2];
        double walk = stage.WalkSeconds;

        for (int i = 0; i < 3; i++)
        {
            _market.Take(ShopCategory.Equipment);
        }

        int added = _prices.Tuning.BagBiteAmount + _prices.Tuning.SteelTeethBiteAmount;
        double shoes = _prices.Tuning.WheelShoesWalkTimeRatio;
        double wings = _prices.Tuning.WingedWalkTimeRatio;

        Assert.That(_stats.RollBiteAmount(worker, out _), Is.EqualTo(1 + added));
        Assert.That(_stats.RollBiteAmount(soldier, out _), Is.EqualTo(_prices.Tuning.SoldierBiteAmount + added));
        Assert.That(_stats.RollBiteAmount(winged, out _), Is.EqualTo(1 + added));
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

    [Test]
    public void SlidePieceBecomesMoneyOnlyInHoleAndSurvivesReopen()
    {
        HeistGame game = Open(snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Donut, 60) }, ShopItem.Slide);

        RunUntil(game, () => game.SlideCargos.Count > 0);
        decimal rolling = game.SlideCargos.Sum(cargo => cargo.Amount);
        decimal carried = game.Ants.Sum(ant => ant.CargoAmount);

        Assert.That(rolling, Is.GreaterThan(0m));
        Assert.That(game.GroundMoney.Amount, Is.Zero);
        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(rolling + carried));

        RunUntil(game, () => game.GroundMoney.Amount > 0m);
        Assert.That(game.HoleQueue, Is.Empty);
    }

    [Test]
    public void NearLootAndWingedAntDoNotUseSlide()
    {
        LootTable table = new(_prices.Loots, new Random(1));
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);
        ColonyAnt winged = new(ColonyAntKind.Winged, 0d);

        for (int i = 0; i < 11; i++)
        {
            table.Place(LootKind.Sugar);
        }

        table.Place(LootKind.Donut);
        Assert.That(_stats.UsesSlide(worker, table.Loots[11]), Is.False);

        for (int i = 0; i < 3; i++)
        {
            _market.Take(ShopCategory.Map);
        }

        Assert.That(_stats.UsesSlide(worker, table.Loots[9]), Is.False);
        Assert.That(_stats.UsesSlide(worker, table.Loots[10]), Is.True);
        Assert.That(_stats.UsesSlide(worker, table.Loots[11]), Is.True);
        Assert.That(_stats.UsesSlide(winged, table.Loots[11]), Is.False);
    }

    // 구멍이 막히면 미끄럼틀의 짐도 끝에서 기다리고, 먼저 온 개미 뒤에 들어간다.
    [Test]
    public void SlideCargoKeepsArrivalOrderWithAnts()
    {
        SlideLane lane = new();
        lane.Add(5m, 1d);
        lane.Advance(0.5, 2);
        Assert.That(lane.IsNext, Is.False);

        lane.Advance(0.6, 2);
        Assert.That(lane.Cargos[0].IsWaiting, Is.True);
        lane.LetAntPass();
        Assert.That(lane.IsNext, Is.False);
        lane.LetAntPass();

        Assert.That(lane.IsNext, Is.True);
        Assert.That(lane.TakeNext(), Is.EqualTo(5m));
        Assert.That(lane.Cargos, Is.Empty);
    }

    [Test]
    public void LedgerPlacesOneLootAndPickedMoneyRepaysFirst()
    {
        HeistGame game = Open(
            snapshot =>
            {
                snapshot.Balance = new Money(50m);
                snapshot.GroundMoney = new Money(300m);
            },
            ShopItem.Ledger);

        Assert.That(game.PlaceLoot(LootKind.Watermelon), Is.EqualTo(HeistFailure.None));
        Assert.That((game.Balance.Amount, game.Debt.Amount), Is.EqualTo((50m, 270m)));

        game.Advance(0.2);
        Assert.That(game.PlaceLoot(LootKind.Watermelon), Is.EqualTo(HeistFailure.NotEnoughMoney));

        Assert.That(game.Collect(150m), Is.EqualTo(150m));
        Assert.That((game.Balance.Amount, game.Debt.Amount), Is.EqualTo((50m, 120m)));

        game.Collect(150m);
        Assert.That((game.Balance.Amount, game.Debt.Amount), Is.EqualTo((80m, 0m)));
        Assert.That(game.CanPlaceOnCredit(LootKind.Watermelon), Is.True);
    }

    [Test]
    public void ErrandAndMissingLedgerNeverBorrow()
    {
        HeistGame errand = Open(
            snapshot =>
            {
                snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.Errand, 1 } };
                snapshot.ErrandLoot = LootKind.Car;
            },
            ShopItem.Ledger);
        errand.Advance(0.1);

        Assert.That(errand.Debt.Amount, Is.Zero);
        Assert.That(errand.Loots.Count, Is.EqualTo(1));
        Assert.That(Open(_ => { }).PlaceLoot(LootKind.Car), Is.EqualTo(HeistFailure.NotEnoughMoney));
    }

    [Test]
    public void SecondTheftMakesNextLootGoldenOnce()
    {
        HeistGame game = Open(
            snapshot =>
            {
                snapshot.Loots = Array.Empty<HeistLootSnapshot>();
                snapshot.LiftedKinds = new[] { LootKind.Sugar };
            },
            ShopItem.GoldenOrder);
        List<bool> golden = new();

        for (int i = 0; i < 8; i++)
        {
            Assert.That(game.PlaceLoot(LootKind.Sugar), Is.EqualTo(HeistFailure.None));
            golden.Add(game.Loots[0].IsGolden);
            RunUntil(game, () => game.Loots.Count == 0);
        }

        Assert.That(golden, Is.EqualTo(new[] { false, false, true, false, true, false, true, false }));
    }

    [Test]
    public void GoldenLootPaysTripleForPieceAndWhole()
    {
        HeistGame game = Open(snapshot => snapshot.Loots = new[] { CreateLoot(LootKind.Sugar, 1, true) });
        RunUntil(game, () => game.GroundMoney.Amount > 0m);
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(3m));

        LootTable table = new(_prices.Loots, new Random(1));
        table.Place(LootKind.Car, true);
        Assert.That(_stats.CalculatePiecePrice(table.Loots[0], _prices.Loots[3]), Is.EqualTo(45m));
    }
}
