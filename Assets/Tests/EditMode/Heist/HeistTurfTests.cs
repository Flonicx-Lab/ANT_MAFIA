using System;
using System.Linq;
using NUnit.Framework;

// 차지한 구역이 금고로 바치는 상납금과 이자를 확인한다.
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

        // 식탁보 $15와 정원 $400의 5%다.
        Assert.That(game.Safe.Amount.Amount, Is.EqualTo(20.75m));
        Assert.That(game.Balance.Amount, Is.Zero);

        Run(game, 30);
        Assert.That(game.Safe.Interest.Amount, Is.EqualTo(2.075m));

        // 이자 $2.075에는 이자가 붙지 않는다.
        Run(game, 30);
        Assert.That(game.Safe.Interest.Amount, Is.EqualTo(2.075m + 4.15m));
    }

    [Test]
    public void EmptyingSafePaysOnce()
    {
        HeistGame game = CreateGame(2, 1);
        Run(game, 30.05);

        Assert.That(game.EmptySafe().Amount, Is.EqualTo(0.75m));
        Assert.That(game.EmptySafe().Amount, Is.Zero);
        Assert.That(game.Balance.Amount, Is.EqualTo(0.75m));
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
