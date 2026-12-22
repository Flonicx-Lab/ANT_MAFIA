using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 일개미를 간부로 합치는 규칙과, 간부가 나르고 들고 곁을 재촉하는 몫을 확인한다.
public class HeistCapoTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    private HeistGame CreateGame(int workerCount)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], workerCount).ToArray();

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }

    private static void Run(HeistGame game, double seconds)
    {
        for (int i = 0; i < seconds * 10; i++)
        {
            game.Advance(0.1);
        }
    }

    private CrewStats CreateStats()
    {
        return new CrewStats(_prices, new CrewLevels(_prices.Purchases),
            new BlackMarket(_prices.ShopItems, new Random(1)), new Random(1));
    }

    [Test]
    public void MergingTurnsFiveWorkersIntoOneCapo()
    {
        HeistGame game = CreateGame(12);

        Assert.That(game.MergeCapo(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.Ants.Count, Is.EqualTo(8));
        Assert.That(game.Capos.Count, Is.EqualTo(1));
        Assert.That(game.Balance.Amount, Is.Zero);
    }

    [Test]
    public void FirstTwoAntsAreNotMerged()
    {
        HeistGame game = CreateGame(6);

        Assert.That(game.Capos.MissingCount, Is.EqualTo(1));
        Assert.That(game.MergeCapo(), Is.EqualTo(HeistFailure.NotEnoughAnts));
        Assert.That(game.Ants.Count, Is.EqualTo(6));
    }

    [Test]
    public void CapoCountStopsAtLimit()
    {
        HeistGame game = CreateGame(60);

        for (int i = 0; i < 5; i++)
        {
            Assert.That(game.MergeCapo(), Is.EqualTo(HeistFailure.None));
        }

        Assert.That(game.MergeCapo(), Is.EqualTo(HeistFailure.MaxReached));
        Assert.That(game.Ants.Count, Is.EqualTo(40));
    }

    [Test]
    public void VeteranBecomesCapoAndKeepsItsEvolution()
    {
        HeistSnapshot snapshot = CreateGame(9).CreateSnapshot();
        var ants = new List<HeistAntSnapshot>(snapshot.Ants);
        ants[3] = new HeistAntSnapshot
        {
            Kind = ColonyAntKind.Worker, Evolution = AntEvolution.Sticky, CarryCounts = new[] { 0, 5, 0, 0 }
        };
        snapshot.Ants = ants;
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        ColonyAnt veteran = game.Ants[3];
        game.MergeCapo();

        Assert.That(veteran.IsCapo, Is.True);
        Assert.That(veteran.Evolution, Is.EqualTo(AntEvolution.Sticky));
        Assert.That(game.Ants, Does.Contain(veteran));
    }

    // 어느 순간에 합쳐도 돈, 구멍 앞 줄, 장물에 붙은 수가 어긋나지 않는다.
    [Test]
    public void MergingKeepsCarriedMoneyQueueAndBiters([Range(1, 12)] int second)
    {
        HeistGame game = CreateGame(20);
        Run(game, second);
        decimal before = game.CreateSnapshot().GroundMoney.Amount;

        Assert.That(game.MergeCapo(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.MergeCapo(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(before));
        Assert.That(game.HoleQueue.All(game.Ants.Contains), Is.True);
        Assert.That(game.Loots.Sum(loot => loot.BiterCount),
            Is.EqualTo(game.Ants.Count(ant => ant.State == AntState.Biting)));

        foreach (Loot loot in game.Loots)
        {
            Assert.That(loot.HasCapo, Is.EqualTo(game.Ants.Any(ant => ant.IsCapo && ant.Target == loot)));
        }
    }

    [Test]
    public void SeizingNeverTakesCapo()
    {
        HeistGame game = CreateGame(8);
        game.MergeCapo();

        Assert.That(game.SeizeStage(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.Capos.Count, Is.EqualTo(1));
        Assert.That(game.Ants.Count, Is.EqualTo(2));
    }

    [Test]
    public void CapoBitesAndLiftsForSix()
    {
        CrewStats stats = CreateStats();
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);
        ColonyAnt capo = new(ColonyAntKind.Worker, 0d);
        capo.Promote();

        Assert.That(stats.RollBiteAmount(capo, out _), Is.EqualTo(stats.RollBiteAmount(worker, out _) * 6));
        Assert.That(stats.CalculateLiftStrength(capo), Is.EqualTo(stats.CalculateLiftStrength(worker) * 6));
    }

    [Test]
    public void CapoHurriesOnlyWorkersOnSameLoot()
    {
        CrewStats stats = CreateStats();
        Loot shared = new(new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }, 0);
        Loot other = new(new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }, 1);
        ColonyAnt near = new(ColonyAntKind.Worker, 0d);
        ColonyAnt far = new(ColonyAntKind.Worker, 0d);
        ColonyAnt capo = new(ColonyAntKind.Worker, 0d);
        near.Bite(shared, 1d);
        far.Bite(other, 1d);
        capo.Bite(shared, 1d);

        // 뜯는 도중에 간부가 되어도 바로 재촉한다.
        capo.Promote();

        Assert.That(stats.CalculateBitePace(near), Is.EqualTo(1.25));
        Assert.That(stats.CalculateBitePace(far), Is.EqualTo(1d));
        Assert.That(stats.CalculateBitePace(capo), Is.EqualTo(1d));

        capo.Wait();
        Assert.That(stats.CalculateBitePace(near), Is.EqualTo(1d));
    }

    // 합치기의 목적은 화면의 개미와 구멍 앞 줄을 줄이는 것이다. 자동차를 연 뒤부터 견준다.
    [Test]
    public void MergingLeavesFewerAntsAndShorterQueue()
    {
        (double plainAnts, double plainQueue, double plainSeconds) = Measure(HeistPlayStyle.Bottleneck);
        (double mergedAnts, double mergedQueue, double mergedSeconds) = Measure(HeistPlayStyle.Merges);
        TestContext.WriteLine($"합치기 전 개미 {plainAnts:0.0} 줄 {plainQueue:0.0} 판 {plainSeconds:0}초");
        TestContext.WriteLine($"합친 뒤 개미 {mergedAnts:0.0} 줄 {mergedQueue:0.0} 판 {mergedSeconds:0}초");

        Assert.That(mergedAnts, Is.LessThan(plainAnts));
        Assert.That(mergedQueue, Is.LessThan(plainQueue));
    }

    private static (double Ants, double Queue, double Seconds) Measure(HeistPlayStyle style)
    {
        const double LimitSeconds = 1800;
        double ants = 0d;
        double queue = 0d;
        double seconds = 0d;
        int samples = 0;

        for (int seed = 1; seed <= 8; seed++)
        {
            HeistPriceTable prices = HeistTestPrices.Create();
            HeistGame game = new(prices, new Random(seed));
            HeistAutoPlayer player = new(prices, game, style);

            for (int second = 0; second < LimitSeconds && !game.IsFinished; second++)
            {
                player.Play(1d);
                seconds++;

                if (game.UnlockedLoot >= LootKind.Car)
                {
                    ants += game.Ants.Count;
                    queue += game.HoleQueue.Count;
                    samples++;
                }
            }
        }

        return (ants / samples, queue / samples, seconds / 8d);
    }
}
