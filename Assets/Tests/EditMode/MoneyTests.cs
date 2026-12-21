using System;
using NUnit.Framework;

// Money가 음수를 막고 소수를 보존하는지 확인한다.
public class MoneyTests
{
    [Test]
    public void 음수로_만들면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-0.01m));
    }

    [Test]
    public void 가진_것보다_많이_빼면_예외가_난다()
    {
        var money = new Money(1m);

        Assert.Throws<ArgumentOutOfRangeException>(() => money.Subtract(new Money(1.01m)));
    }

    [Test]
    public void 더하고_빼도_소수를_버리지_않는다()
    {
        Money money = new Money(0.75m).Add(new Money(4.6656m)).Subtract(new Money(0.0001m));

        Assert.AreEqual(5.4155m, money.Amount);
    }

    [TestCase(4.25, true)]
    [TestCase(4.26, false)]
    public void 가격이_잔액_이하일_때만_살_수_있다(double cost, bool isAffordable)
    {
        Assert.AreEqual(isAffordable, new Money(4.25m).CanAfford(new Money((decimal)cost)));
    }
}
