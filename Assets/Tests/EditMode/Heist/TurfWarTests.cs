using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 총공격의 힘 견주기, 이기고 지는 때, 회복, 개미와 돈이 그대로인지를 확인한다.
public class TurfWarTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
        _prices.Stages[1].OwnerStrength = 10; // 힘을 견주는 규칙만 보므로 값을 맞춰도 바뀌지 않게 한다
    }

    private static HeistAntSnapshot CreateAnt(ColonyAntKind kind, bool isCapo = false)
    {
        return new HeistAntSnapshot { Kind = kind, IsCapo = isCapo, CarryCounts = new[] { 1, 2, 0, 0 } };
    }

    private HeistGame CreateGame(int workerCount, int seed = 1, params HeistAntSnapshot[] others)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(CreateAnt(ColonyAntKind.Worker), workerCount).Concat(others).ToArray();

        return HeistGame.Restore(_prices, new Random(seed), snapshot);
    }

    private static void Run(HeistGame game, double seconds)
    {
        for (int i = 0; i < Math.Round(seconds * 10); i++)
        {
            game.Advance(0.1);
        }
    }

    // 간부와 조원 넷은 합쳐서 여섯이다.
    [Test]
    public void StrengthAddsUpByAntKind()
    {
        HeistGame game = CreateGame(6, 1, CreateAnt(ColonyAntKind.Winged), CreateAnt(ColonyAntKind.Soldier),
            CreateAnt(ColonyAntKind.Worker, true));

        Assert.That(game.War.CrewStrength, Is.EqualTo(2 + 3 + 4 + 6));
        Assert.That(game.War.OwnerStrength, Is.EqualTo(10));
    }

    [TestCase(7, FightOdds.Losing)]
    [TestCase(8, FightOdds.Close)]
    [TestCase(9, FightOdds.Close)]
    [TestCase(10, FightOdds.Close)]
    [TestCase(11, FightOdds.Winning)]
    public void OddsFollowStrength(int workerCount, FightOdds odds)
    {
        Assert.That(CreateGame(workerCount).War.Odds, Is.EqualTo(odds));
    }

    [Test]
    public void EnoughStrengthAlwaysWinsAndShortStrengthAlwaysLoses([Range(1, 12)] int seed)
    {
        HeistGame strong = CreateGame(11, seed);
        HeistGame weak = CreateGame(7, seed);
        strong.AttackOwner();
        weak.AttackOwner();
        Run(strong, 8.1);
        Run(weak, 8.1);

        Assert.That(strong.StageIndex, Is.EqualTo(1));
        Assert.That(strong.War.IsRecovering, Is.False);
        Assert.That(weak.StageIndex, Is.Zero);
        Assert.That(weak.War.IsRecovering, Is.True);
    }

    [Test]
    public void EqualStrengthIsEvenAndLessStrengthWinsLess()
    {
        int eight = Enumerable.Range(1, 300).Count(seed => WinsWith(8, seed));
        int nine = Enumerable.Range(1, 300).Count(seed => WinsWith(9, seed));

        int even = Enumerable.Range(1, 300).Count(seed => WinsWith(10, seed));

        // 힘이 같으면 반반이다. 8은 여섯 중 하나, 9는 셋 중 하나다.
        Assert.That(eight, Is.InRange(25, 75));
        Assert.That(nine, Is.InRange(75, 125));
        Assert.That(even, Is.InRange(125, 175));
    }

    [Test]
    public void EveryAntComesBackUnchanged([Values(6, 14)] int workerCount)
    {
        HeistGame game = CreateGame(workerCount, 1, CreateAnt(ColonyAntKind.Worker, true));
        List<ColonyAnt> before = game.Ants.ToList();
        int[] carryCounts = before.Select(ant => ant.CarryCount).ToArray();
        game.AttackOwner();

        Assert.That(game.Ants.All(ant => ant.State == AntState.Fighting), Is.True);
        Assert.That(game.Ants.Select(ant => ant.CarryCount), Is.EqualTo(carryCounts));

        Run(game, 8.1);

        Assert.That(game.Ants, Is.EqualTo(before));
        Assert.That(game.Ants.Any(ant => ant.State == AntState.Fighting), Is.False);
        Assert.That(game.Capos.Count, Is.EqualTo(1));
    }

    // 어느 순간에 싸우러 가도 물고 있던 짐의 값이 사라지거나 두 번 생기지 않는다.
    [Test]
    public void AttackingKeepsCarriedMoneyAndQueue([Range(1, 12)] int second)
    {
        HeistGame game = CreateGame(20);
        Run(game, second);
        decimal before = game.CreateSnapshot().GroundMoney.Amount;

        Assert.That(game.AttackOwner(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(before));
        Assert.That(game.HoleQueue, Is.Empty);
        Assert.That(game.Loots.Sum(loot => loot.BiterCount), Is.Zero);
    }

    [Test]
    public void FightingAntsDoNotWork()
    {
        HeistGame game = CreateGame(10);
        Run(game, 3);
        game.AttackOwner();
        int pieces = game.Loots.Sum(loot => loot.RemainingPieces);
        Run(game, 7.5);

        Assert.That(game.War.IsFighting, Is.True);
        Assert.That(game.Loots.Sum(loot => loot.RemainingPieces), Is.EqualTo(pieces));
    }

    [Test]
    public void TributeIsRefusedOnlyWhileFighting()
    {
        HeistSnapshot snapshot = CreateGame(5).CreateSnapshot();
        snapshot.Balance = new Money(1000m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        game.AttackOwner();

        Assert.That(game.ExpandStage(), Is.EqualTo(HeistFailure.Fighting));
        Assert.That(game.AttackOwner(), Is.EqualTo(HeistFailure.Fighting));
        Assert.That(game.Balance.Amount, Is.EqualTo(1000m));

        Run(game, 8.1);

        Assert.That(game.AttackOwner(), Is.EqualTo(HeistFailure.Recovering));
        Assert.That(game.ExpandStage(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.StageIndex, Is.EqualTo(1));
    }

    [Test]
    public void BruisesHalvePaceForThirtySeconds()
    {
        HeistGame game = CreateGame(5);
        game.AttackOwner();
        Run(game, 8.1);

        Assert.That(game.Ants.All(ant => ant.IsBruised), Is.True);
        Assert.That(game.Ants[0].WorkPace, Is.EqualTo(0.5));

        Run(game, 29.5);
        Assert.That(game.CheckAttack(), Is.EqualTo(HeistFailure.Recovering));

        Run(game, 1);
        Assert.That(game.Ants.Any(ant => ant.IsBruised), Is.False);
        Assert.That(game.CheckAttack(), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void SavingWhileFightingGoesBackToBeforeFight()
    {
        HeistGame game = CreateGame(10);
        game.AttackOwner();
        Run(game, 4);
        HeistGame restored = HeistGame.Restore(_prices, new Random(1), game.CreateSnapshot());

        Assert.That(restored.StageIndex, Is.Zero);
        Assert.That(restored.War.IsFighting, Is.False);
        Assert.That(restored.Ants.Count, Is.EqualTo(10));
        Assert.That(restored.CheckAttack(), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void LastStageHasNoOwner()
    {
        HeistSnapshot snapshot = CreateGame(28).CreateSnapshot();
        snapshot.StageIndex = 4;
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        Assert.That(game.AttackOwner(), Is.EqualTo(HeistFailure.MaxReached));
        Assert.That(game.ExpandStage(), Is.EqualTo(HeistFailure.MaxReached));
    }

    private bool WinsWith(int workerCount, int seed)
    {
        HeistGame game = CreateGame(workerCount, seed);
        game.AttackOwner();
        Run(game, 8.1);

        return game.StageIndex == 1;
    }
}
