using NUnit.Framework;

// 최근 10초 매출이 이어 온 매출과 다시 센 앞의 매출을 빼고, 10초가 지난 매출만 덜어 내는지 확인한다.
public class RecentRevenueTests
{
    [Test]
    public void 처음_받은_누적_매출은_번_돈으로_세지_않는다()
    {
        var recent = new RecentRevenue();

        recent.Record(new Money(500m));

        Assert.AreEqual(0m, recent.Amount);
    }

    [Test]
    public void 늘어난_만큼만_더하고_같은_누적_매출은_다시_세지_않는다()
    {
        RecentRevenue recent = CreateStarted();

        recent.Record(new Money(508m));
        recent.Record(new Money(508m));

        Assert.AreEqual(8m, recent.Amount);
    }

    [Test]
    public void 매출은_10초가_지나면_번_순서대로_빠진다()
    {
        RecentRevenue recent = CreateStarted();
        recent.Record(new Money(508m));
        recent.Advance(4m);
        recent.Record(new Money(514m));

        Assert.IsFalse(recent.Advance(5.9m));
        Assert.AreEqual(14m, recent.Amount);
        Assert.IsTrue(recent.Advance(0.1m));
        Assert.AreEqual(6m, recent.Amount);
        Assert.IsTrue(recent.Advance(4m));
        Assert.AreEqual(0m, recent.Amount);
    }

    [Test]
    public void 다시_세면_그때까지의_매출은_빼고_새로_번_돈만_센다()
    {
        RecentRevenue recent = CreateStarted();
        recent.Record(new Money(508m));

        recent.Restart(new Money(6900m));
        recent.Record(new Money(6916m));

        Assert.AreEqual(16m, recent.Amount);
    }

    private static RecentRevenue CreateStarted()
    {
        var recent = new RecentRevenue();
        recent.Record(new Money(500m));

        return recent;
    }
}
