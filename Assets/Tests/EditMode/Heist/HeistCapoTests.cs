using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 일개미 다섯이 한 조가 되는 규칙과, 조가 함께 뜯고 빨리 일하고 한꺼번에 넣는 몫을 확인한다.
public class HeistCapoTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    private HeistGame CreateGame(int workerCount, decimal balance = 1000000m, int honeyPotCount = 0)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], workerCount).ToArray();
        snapshot.Balance = new Money(balance);
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.HoneyPot, honeyPotCount } };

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
            HeistTestPrices.CreateMarket(_prices, new Random(1)), new Random(1));
    }

    private static CapoSquad CreateSquad(int memberCount)
    {
        CapoSquad squad = new(1, new ColonyAnt(ColonyAntKind.Worker, 0d));

        for (int i = 0; i < memberCount; i++)
        {
            squad.Enlist(new ColonyAnt(ColonyAntKind.Worker, 0d));
        }

        return squad;
    }

    [Test]
    public void PromotingKeepsEveryAntAndLeadsFour()
    {
        HeistGame game = CreateGame(12);
        List<ColonyAnt> before = game.Ants.ToList();

        Assert.That(game.PromoteCapo(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.Ants, Is.EqualTo(before));
        Assert.That(game.Capos.Count, Is.EqualTo(1));
        Assert.That(game.Ants.Count(ant => ant.IsCapo), Is.EqualTo(1));
        Assert.That(game.Ants.Count(ant => ant.Squad != null && !ant.IsCapo), Is.EqualTo(4));
    }

    [Test]
    public void EachPromotionCostsMore()
    {
        HeistGame game = CreateGame(30, 1000m);
        decimal first = game.Capos.Cost.Amount;
        game.PromoteCapo();

        Assert.That(game.Balance.Amount, Is.EqualTo(1000m - first));
        Assert.That(game.Capos.Cost.Amount, Is.GreaterThan(first));
    }

    [Test]
    public void PromotingWithoutMoneyChangesNothing()
    {
        HeistGame game = CreateGame(12, _prices.Tuning.CapoFirstCost - 0.01m);
        decimal balance = game.Balance.Amount;

        Assert.That(game.PromoteCapo(), Is.EqualTo(HeistFailure.NotEnoughMoney));
        Assert.That(game.Balance.Amount, Is.EqualTo(balance));
        Assert.That(game.Ants.All(ant => ant.Squad == null), Is.True);
    }

    [Test]
    public void FirstTwoAntsStayOutOfSquads()
    {
        HeistGame game = CreateGame(6);

        Assert.That(game.Capos.MissingCount, Is.EqualTo(1));
        Assert.That(game.PromoteCapo(), Is.EqualTo(HeistFailure.NotEnoughAnts));
        Assert.That(game.Ants.All(ant => ant.Squad == null), Is.True);
    }

    [Test]
    public void SquadCountStopsAtLimit()
    {
        HeistGame game = CreateGame(60);

        for (int i = 0; i < 5; i++)
        {
            Assert.That(game.PromoteCapo(), Is.EqualTo(HeistFailure.None));
        }

        Assert.That(game.PromoteCapo(), Is.EqualTo(HeistFailure.MaxReached));
        Assert.That(game.Capos.Squads.Select(squad => squad.Number), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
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
        game.PromoteCapo();

        Assert.That(game.Ants[3].IsCapo, Is.True);
        Assert.That(game.Ants[3].Evolution, Is.EqualTo(AntEvolution.Sticky));
    }

    // 어느 순간에 승진해도 하던 일, 물고 있던 짐, 구멍 앞 줄이 그대로다.
    [Test]
    public void PromotingDoesNotDisturbWork([Range(1, 12)] int second)
    {
        HeistGame game = CreateGame(20);
        Run(game, second);
        decimal ground = game.CreateSnapshot().GroundMoney.Amount;
        var states = game.Ants.Select(ant => (ant.State, ant.RemainingSeconds, ant.LoadAmount)).ToList();
        List<ColonyAnt> queue = game.HoleQueue.ToList();
        game.PromoteCapo();
        game.PromoteCapo();

        Assert.That(game.Ants.Select(ant => (ant.State, ant.RemainingSeconds, ant.LoadAmount)), Is.EqualTo(states));
        Assert.That(game.HoleQueue, Is.EqualTo(queue));
        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(ground));
    }

    [Test]
    public void FightingWorkersAreNotPromoted()
    {
        HeistGame game = CreateGame(12);
        game.AttackOwner();

        Assert.That(game.PromoteCapo(), Is.EqualTo(HeistFailure.NotEnoughAnts));
        Assert.That(game.Balance.Amount, Is.EqualTo(1000000m));
    }

    // 조가 모자라도 한 조의 힘은 합치던 때의 간부 한 마리와 같다.
    [Test]
    public void SquadLiftsAndFightsForSix([Range(0, 4)] int memberCount)
    {
        CrewStats stats = CreateStats();
        CapoSquad squad = CreateSquad(memberCount);
        List<ColonyAnt> ants = squad.Members.Append(squad.Capo).ToList();
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);

        Assert.That(ants.Sum(stats.CalculateFightStrength), Is.EqualTo(6));
        Assert.That(ants.Sum(stats.CalculateLiftStrength), Is.EqualTo(stats.CalculateLiftStrength(worker) * 6));
    }

    [Test]
    public void MembersWorkFasterButBiteAsMuchAsWorker()
    {
        CrewStats stats = CreateStats();
        CapoSquad squad = CreateSquad(4);
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);
        Loot loot = new(new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }, 0);
        squad.Members[0].Bite(loot, 1d);
        squad.Capo.Bite(loot, 1d);

        Assert.That(stats.CalculateBitePace(squad.Members[0]), Is.EqualTo(_prices.Tuning.CapoCrewPaceRatio));
        Assert.That(stats.CalculateSquadPace(squad.Members[0]), Is.EqualTo(_prices.Tuning.CapoCrewPaceRatio));
        Assert.That(stats.CalculateBitePace(squad.Capo), Is.EqualTo(1d));
        Assert.That(stats.CalculateBiteAmount(squad.Members[0]), Is.EqualTo(stats.CalculateBiteAmount(worker)));
        Assert.That(stats.CalculateBiteAmount(squad.Capo), Is.EqualTo(stats.CalculateBiteAmount(worker)));
    }

    // 조원은 자리가 있는 한 간부가 고른 장물로만 가고, 자리가 없으면 다른 장물을 문다.
    [Test]
    public void MembersFollowCapoWhileThereIsRoom()
    {
        HeistSnapshot snapshot = CreateGame(7).CreateSnapshot();
        snapshot.StageIndex = 2;
        snapshot.UnlockedLoot = LootKind.Watermelon;
        snapshot.Loots = Enumerable.Range(0, 3)
            .Select(_ => new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }).ToArray();
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        game.PromoteCapo();
        ColonyAnt member = game.Capos.Squads[0].Members[0];
        game.Capos.Squads[0].Choose(game.Capos.Squads[0].Capo, game.Loots[2]);

        Assert.That(game.FindBiteTarget(member, _ => true), Is.EqualTo(game.Loots[2]));
        Assert.That(game.FindBiteTarget(member, loot => loot != game.Loots[2]), Is.EqualTo(game.Loots[0]));
        Assert.That(game.FindBiteTarget(game.Ants.First(ant => ant.Squad == null), _ => true),
            Is.EqualTo(game.Loots[0]));

        game.Loots[2].TakePieces(60);
        Assert.That(game.FindBiteTarget(member, _ => true), Is.EqualTo(game.Loots[0]));
    }

    [TestCase(1, 5)]
    [TestCase(0, 1)]
    public void HoneyPotTakesWholeSquadInOneTurn(int honeyPotCount, int expectedCount)
    {
        CrewLevels levels = new(_prices.Purchases);
        levels.Restore(new Dictionary<HeistPurchase, int> { { HeistPurchase.HoneyPot, honeyPotCount } });
        CrewStats stats = new(_prices, levels, HeistTestPrices.CreateMarket(_prices, new Random(1)), new Random(1));
        HoleGate gate = new(stats, _prices.Tuning);
        CapoSquad squad = CreateSquad(4);
        ColonyAnt stranger = new(ColonyAntKind.Worker, 0d);
        gate.Add(squad.Members[0]);
        gate.Add(stranger);
        squad.Members.Skip(1).Append(squad.Capo).ToList().ForEach(gate.Add);

        // 굴이 막힌 동안에는 꿀단지개미만 받는다.
        if (honeyPotCount > 0)
        {
            gate.Block(10d);
        }

        gate.Advance(1d);
        List<ColonyAnt> turn = gate.TakeTurn().ToList();

        Assert.That(turn.Count, Is.EqualTo(expectedCount));
        Assert.That(turn.All(ant => ant.IsReceivedByHoneyPot), Is.EqualTo(honeyPotCount > 0));
    }

    // 승진해도 병목이 남아, 굴 앞 줄이 합치던 때보다 길다. 합치던 때는 같은 방법으로 0.31마리였다.
    [Test]
    public void PromotingKeepsQueueAtHole()
    {
        const double MergedQueue = 0.31;
        (double plainQueue, double plainSeconds) = Measure(HeistPlayStyle.Bottleneck);
        (double squadQueue, double squadSeconds) = Measure(HeistPlayStyle.Promotes);
        TestContext.WriteLine($"승진하지 않음 줄 {plainQueue:0.00} 판 {plainSeconds:0}초");
        TestContext.WriteLine($"승진함 줄 {squadQueue:0.00} 판 {squadSeconds:0}초");

        Assert.That(squadQueue, Is.GreaterThan(MergedQueue));
        Assert.That(squadSeconds, Is.LessThan(plainSeconds));
    }

    private static (double Queue, double Seconds) Measure(HeistPlayStyle style)
    {
        const int RunCount = 48; // 적으면 판마다 다른 길이에 묻힌다
        const int GardenIndex = 2;
        double queue = 0d;
        double seconds = 0d;

        for (int seed = 1; seed <= RunCount; seed++)
        {
            HeistPriceTable prices = HeistTestPrices.Create();
            HeistGame game = new(prices, new Random(seed));
            HeistAutoPlayer player = new(prices, game, style);
            int samples = 0;
            int queued = 0;
            player.Shopping += shopped =>
            {
                samples += shopped.StageIndex >= GardenIndex ? 1 : 0;
                queued += shopped.StageIndex >= GardenIndex ? shopped.HoleQueue.Count : 0;
            };
            seconds += player.Play(1800) ?? 1800;
            queue += queued / (double)samples;
        }

        return (queue / RunCount, seconds / RunCount);
    }
}
