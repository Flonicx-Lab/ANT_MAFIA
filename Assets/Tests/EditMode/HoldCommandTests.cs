using NUnit.Framework;

// 누르고 있는 시간이 0.5초 간격의 지휘 횟수로 바뀌는지 확인한다.
public class HoldCommandTests
{
    private const float IntervalSeconds = 0.5f;

    [Test]
    public void 간격이_차기_전에는_지휘하지_않는다()
    {
        var holdCommand = new HoldCommand(IntervalSeconds);

        Assert.AreEqual(0, holdCommand.Advance(0.49f));
    }

    [Test]
    public void 간격이_차면_한_번_지휘한다()
    {
        var holdCommand = new HoldCommand(IntervalSeconds);

        Assert.AreEqual(1, holdCommand.Advance(0.5f));
    }

    [Test]
    public void 남은_시간은_다음_간격에_이어진다()
    {
        var holdCommand = new HoldCommand(IntervalSeconds);

        holdCommand.Advance(0.3f);

        Assert.AreEqual(1, holdCommand.Advance(0.3f));
        Assert.AreEqual(0, holdCommand.Advance(0.3f));
    }

    [Test]
    public void 한_번에_긴_시간이_흐르면_간격_수만큼_지휘한다()
    {
        var holdCommand = new HoldCommand(IntervalSeconds);

        Assert.AreEqual(3, holdCommand.Advance(1.6f));
    }

    [Test]
    public void 처음부터_다시_누르면_쌓인_시간을_버린다()
    {
        var holdCommand = new HoldCommand(IntervalSeconds);
        holdCommand.Advance(0.4f);

        holdCommand.Reset();

        Assert.AreEqual(0, holdCommand.Advance(0.2f));
    }
}
