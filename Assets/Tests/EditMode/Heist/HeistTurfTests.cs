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

    private HeistManager CreateGame(int workerCount, int stageIndex = 0, decimal balance = 0m)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], workerCount).ToArray();
        snapshot.StageIndex = stageIndex;
        snapshot.Balance = new Money(balance);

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
    public void HomeStagePaysNoTribute()
    {
        HeistManager heist = CreateGame(2);
        Run(heist, 100);

        Assert.That(heist.Money.Safe.Amount.Amount, Is.Zero);
    }

    [Test]
    public void TributeWaitsInSafeAndEarnsSimpleInterest()
    {
        HeistManager heist = CreateGame(2, 2);
        Run(heist, 30.05);

        // 차지한 식탁보와 정원 상납금의 5%다.
        decimal tribute = (_prices.Stages[1].ExpandCost + _prices.Stages[2].ExpandCost) * 0.05m;
        Assert.That(heist.Money.Safe.Amount.Amount, Is.EqualTo(tribute));
        Assert.That(heist.Money.Balance.Amount, Is.Zero);

        Run(heist, 30);
        Assert.That(heist.Money.Safe.Interest.Amount, Is.EqualTo(tribute * 0.1m));

        // 이자에는 이자가 붙지 않는다.
        Run(heist, 30);
        Assert.That(heist.Money.Safe.Interest.Amount, Is.EqualTo((tribute * 0.1m) + (tribute * 0.2m)));
    }

    [Test]
    public void EmptyingSafePaysOnce()
    {
        HeistManager heist = CreateGame(2, 1);
        Run(heist, 30.05);

        decimal tribute = _prices.Stages[1].ExpandCost * 0.05m;
        Assert.That(heist.Money.EmptySafe().Amount, Is.EqualTo(tribute));
        Assert.That(heist.Money.EmptySafe().Amount, Is.Zero);
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(tribute));
    }

    [Test]
    public void SafeMoneyRepaysDebtFirst()
    {
        HeistSnapshot snapshot = CreateGame(2, 1).CreateSnapshot();
        snapshot.Debt = new Money(4m);
        snapshot.SafeTribute = new Money(10m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        heist.Money.EmptySafe();

        Assert.That(heist.Money.Debt.Amount, Is.Zero);
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(6m));
    }
}
