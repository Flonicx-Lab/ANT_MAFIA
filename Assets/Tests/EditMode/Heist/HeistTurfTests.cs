using System;
using System.Linq;
using NUnit.Framework;

// 구역을 힘으로 빼앗는 규칙과, 차지한 구역이 금고로 바치는 상납금과 이자를 확인한다.
public class HeistTurfTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    private HeistGame CreateGame(int workerCount, int stageIndex = 0, decimal balance = 0m)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], workerCount).ToArray();
        snapshot.StageIndex = stageIndex;
        snapshot.Balance = new Money(balance);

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
    public void SeizingCostsWorkersAndNoMoney()
    {
        HeistGame game = CreateGame(6, 0, 20m);

        Assert.That(game.SeizeStage(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.StageIndex, Is.EqualTo(1));
        Assert.That(game.Ants.Count, Is.EqualTo(4));
        Assert.That(game.Balance.Amount, Is.EqualTo(20m));
    }

    [Test]
    public void SeizingNeverTakesTheFirstTwoAnts()
    {
        HeistGame game = CreateGame(3);

        Assert.That(game.CanSeizeStage(), Is.False);
        Assert.That(game.SeizeStage(), Is.EqualTo(HeistFailure.NotEnoughAnts));
        Assert.That(game.Ants.Count, Is.EqualTo(3));
        Assert.That(game.StageIndex, Is.Zero);
    }

    [Test]
    public void LastStageCannotBeSeized()
    {
        HeistGame game = CreateGame(28, 4);

        Assert.That(game.SeizeStage(), Is.EqualTo(HeistFailure.MaxReached));
        Assert.That(game.Ants.Count, Is.EqualTo(28));
    }

    // 어느 순간에 빼앗아도 물고 있던 짐의 값이 사라지거나 두 번 생기지 않는다.
    [Test]
    public void SeizingKeepsCarriedMoneyAndQueue([Range(1, 12)] int second)
    {
        HeistGame game = CreateGame(20);
        Run(game, second);
        decimal before = game.CreateSnapshot().GroundMoney.Amount;

        Assert.That(game.SeizeStage(), Is.EqualTo(HeistFailure.None));
        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(before));
        Assert.That(game.HoleQueue.All(game.Ants.Contains), Is.True);
        Assert.That(game.Loots.Sum(loot => loot.BiterCount),
            Is.EqualTo(game.Ants.Count(ant => ant.State == AntState.Biting)));
    }

    [Test]
    public void HomeStagePaysNoTribute()
    {
        HeistGame game = CreateGame(2);
        Run(game, 100);

        Assert.That(game.Safe.Amount.Amount, Is.Zero);
    }

    [Test]
    public void TributeWaitsInSafeAndEarnsSimpleInterest()
    {
        HeistGame game = CreateGame(2, 2);
        Run(game, 30.05);

        // 식탁보 $20과 정원 $600의 5%다.
        Assert.That(game.Safe.Amount.Amount, Is.EqualTo(31m));
        Assert.That(game.Balance.Amount, Is.Zero);

        Run(game, 30);
        Assert.That(game.Safe.Interest.Amount, Is.EqualTo(3.1m));

        // 이자 $3.1에는 이자가 붙지 않는다.
        Run(game, 30);
        Assert.That(game.Safe.Interest.Amount, Is.EqualTo(3.1m + 6.2m));
    }

    [Test]
    public void EmptyingSafePaysOnce()
    {
        HeistGame game = CreateGame(2, 1);
        Run(game, 30.05);

        Assert.That(game.EmptySafe().Amount, Is.EqualTo(1m));
        Assert.That(game.EmptySafe().Amount, Is.Zero);
        Assert.That(game.Balance.Amount, Is.EqualTo(1m));
    }

    [Test]
    public void SafeMoneyRepaysDebtFirst()
    {
        HeistSnapshot snapshot = CreateGame(2, 1).CreateSnapshot();
        snapshot.Debt = new Money(4m);
        snapshot.SafeTribute = new Money(10m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        game.EmptySafe();

        Assert.That(game.Debt.Amount, Is.Zero);
        Assert.That(game.Balance.Amount, Is.EqualTo(6m));
    }
}
