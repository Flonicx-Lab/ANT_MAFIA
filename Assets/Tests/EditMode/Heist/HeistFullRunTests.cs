using System;
using NUnit.Framework;

// 화면 없이 한 판을 끝까지 돌려 확정 스펙의 완료 기준을 확인한다.
public class HeistFullRunTests
{
    private const double LimitSeconds = 1800;

    private static double? Play(HeistPlayStyle style, int seed)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistGame game = new(prices, new Random(seed));

        return new HeistAutoPlayer(prices, game, style).Play(LimitSeconds);
    }

    [Test]
    public void BottleneckPlayerSellsEarthAroundTenMinutes([Range(1, 8)] int seed)
    {
        double? seconds = Play(HeistPlayStyle.Bottleneck, seed);
        TestContext.WriteLine($"막힌 곳 {seconds}");

        Assert.That(seconds, Is.InRange(480d, 720d));
    }

    [Test]
    public void CheapestPlayerFinishesLater([Range(1, 8)] int seed)
    {
        double? bottleneck = Play(HeistPlayStyle.Bottleneck, seed);
        double? cheapest = Play(HeistPlayStyle.Cheapest, seed);
        TestContext.WriteLine($"막힌 곳 {bottleneck}, 싼 것 {cheapest}");

        Assert.That(cheapest ?? double.MaxValue, Is.GreaterThan(bottleneck));
    }

    [Test]
    public void AntsOnlyPlayerCannotFinish([Range(1, 3)] int seed)
    {
        Assert.That(Play(HeistPlayStyle.AntsOnly, seed), Is.Null);
    }

    [Test]
    public void SameSeedAndInputGiveSameResult()
    {
        Assert.That(Play(HeistPlayStyle.Bottleneck, 3), Is.EqualTo(Play(HeistPlayStyle.Bottleneck, 3)));
    }
}
