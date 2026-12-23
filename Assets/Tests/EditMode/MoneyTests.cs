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

    [TestCase("99.994", "$100")]
    [TestCase("12.341", "$12.35")]
    [TestCase("1.2", "$1.20")]
    [TestCase("12", "$12")]
    [TestCase("100.01", "$101")]
    [TestCase("8000", "$8,000")]
    public void 내야_하는_돈은_올려_적는다(string amount, string expected)
    {
        Assert.AreEqual(expected, new Money(decimal.Parse(amount)).ToCostText());
    }

    [TestCase("99.999", "$99.99")]
    [TestCase("12.349", "$12.34")]
    [TestCase("1.2", "$1.20")]
    [TestCase("12", "$12")]
    [TestCase("100.99", "$100")]
    [TestCase("7999.99", "$7,999")]
    public void 가진_돈은_버려_적는다(string amount, string expected)
    {
        Assert.AreEqual(expected, new Money(decimal.Parse(amount)).ToOwnedText());
    }
}
