using System;
using NUnit.Framework;

// 무거운 조각과 통째로 든 장물이 길과 구멍을 막는 규칙을 확인한다.
public class HeistBlockTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
    }

    // 걸음을 느리게 해도 비싼 장물을 놓는 쪽이 늘 이득이어야 한다.
    [Test]
    public void HeavierPieceStillEarnsMorePerAntAndPerCell([Range(1, 4)] int lootIndex, [Values(0, 6)] int walkCount)
    {
        CrewLevels levels = new(_prices.Purchases);
        CrewStats stats = new(_prices, levels, new BlackMarket(_prices.ShopItems, new Random(1)), new Random(1));

        for (int i = 0; i < walkCount; i++)
        {
            levels.Add(HeistPurchase.Walk);
        }

        (double perAnt, double perCell) previous = CalculateEarnings(stats, lootIndex - 1, lootIndex);
        (double perAnt, double perCell) current = CalculateEarnings(stats, lootIndex, lootIndex);

        Assert.That(current.perAnt, Is.GreaterThan(previous.perAnt));
        Assert.That(current.perCell, Is.GreaterThan(previous.perCell));
    }

    private (double PerAnt, double PerCell) CalculateEarnings(CrewStats stats, int lootIndex, int stageIndex)
    {
        ColonyAnt ant = new(ColonyAntKind.Worker, 0d);
        LootSpec loot = _prices.Loots[lootIndex];
        StageSpec stage = _prices.Stages[stageIndex];
        double biteSeconds = stats.CalculateBiteSeconds(ant, loot);
        double tripSeconds = biteSeconds + stats.CalculateWalkSeconds(ant, stage)
            + stats.CalculateCarrySeconds(ant, stage, loot);

        double price = (double)loot.PiecePrice;

        return (price / tripSeconds, price * loot.BiteSpots / biteSeconds / loot.Cells);
    }

    // 막힘은 돈을 깎지 않고 늦추기만 하며, 꿀단지개미가 있으면 막힌 동안에도 받는다.
    [TestCase(HeistPurchase.HoleWidth, 0)]
    [TestCase(HeistPurchase.HoneyPot, 1)]
    public void BlockedHoleDelaysPieceUnlessHoneyPotTakesIt(HeistPurchase purchase, int deliveredWhileBlocked)
    {
        CrewLevels levels = new(_prices.Purchases);
        levels.Add(purchase);
        CrewStats stats = new(_prices, levels, new BlackMarket(_prices.ShopItems, new Random(1)), new Random(1));
        LootTable table = new(_prices.Loots, new Random(1));
        table.Place(LootKind.Sugar);
        AntCrew crew = new(_prices, stats, table);
        crew.Add(ColonyAntKind.Worker, _prices.Stages[0]);
        crew.BlockHole(8d);

        Assert.That(DeliverFor(crew, 7.5), Is.EqualTo(deliveredWhileBlocked));
        Assert.That(crew.IsHoleBlocked, Is.True);
        Assert.That(DeliverFor(crew, 2.0), Is.EqualTo(1 - deliveredWhileBlocked));
    }

    private decimal DeliverFor(AntCrew crew, double seconds)
    {
        decimal delivered = 0m;

        for (int i = 0; i < seconds * 10; i++)
        {
            delivered += crew.Advance(0.1, _prices.Stages[0]);
        }

        return delivered;
    }

    [Test]
    public void LiftedLootBlocksHoleAndPaysWhole()
    {
        _prices.Loots[0].HoleBlockSeconds = 10;
        _prices.Tuning.LiftStrength = 2;
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 4, IsTreasure = true }
        };
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        game.Advance(0.1);
        game.Steal(game.Loots[0]);

        for (int i = 0; i < 70; i++)
        {
            game.Advance(0.1);
        }

        Assert.That(game.GroundMoney.Amount, Is.EqualTo(4m));
        Assert.That(game.IsHoleBlocked, Is.True);
    }
}
