using NUnit.Framework;

// 박자 판정이 확정 스펙의 성공 범위, 실패 되돌림, 도착 규칙을 지키는지 확인한다.
public class BeatJudgeTests
{
    // 모여드는 1초 뒤 1초마다 박자가 오고, 성공 범위는 ±0.15초이며 세 번에 도착한다.
    private static BeatJudge CreateJudge() => new(1m, 1m, 0.15m, 3);

    [Test]
    public void 중심_0_15초_안의_입력은_성공이다()
    {
        BeatJudge judge = CreateJudge();
        judge.Advance(2.15m);

        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.Success, result);
        Assert.AreEqual(1, judge.HitCount);
    }

    [Test]
    public void 중심에서_0_16초_벗어난_입력은_처음부터다()
    {
        BeatJudge judge = CreateJudge();
        judge.Advance(2m);
        judge.Press();
        judge.Advance(1.16m);

        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.Failed, result);
        Assert.AreEqual(0, judge.HitCount);
    }

    [Test]
    public void 입력_없이_박자_범위가_끝나면_실패한다()
    {
        BeatJudge judge = CreateJudge();

        BeatResult result = judge.Advance(2.5m);

        Assert.AreEqual(BeatResult.Failed, result);
    }

    [Test]
    public void 다_맞추면_도착을_한_번만_알린다()
    {
        BeatJudge judge = CreateJudge();
        judge.Advance(2m);
        judge.Press();
        judge.Advance(1m);
        judge.Press();
        judge.Advance(1m);

        BeatResult arrived = judge.Press();
        BeatResult again = judge.Press();
        BeatResult later = judge.Advance(5m);

        Assert.AreEqual(BeatResult.Arrived, arrived);
        Assert.AreEqual(BeatResult.None, again);
        Assert.AreEqual(BeatResult.None, later);
    }

    [Test]
    public void 박자마다_첫_입력만_판정한다()
    {
        BeatJudge judge = CreateJudge();
        judge.Advance(2.3m);
        BeatResult first = judge.Press();

        judge.Advance(0.2m);
        BeatResult second = judge.Press();

        Assert.AreEqual(BeatResult.Failed, first);
        Assert.AreEqual(BeatResult.None, second);
    }

    [Test]
    public void 실패하면_모여드는_것부터_다시_시작한다()
    {
        BeatJudge judge = CreateJudge();
        judge.Advance(2.5m);

        judge.Advance(2m);
        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.Success, result);
    }

    [Test]
    public void 첫_박자_범위가_열리기_전의_입력은_판정하지_않는다()
    {
        BeatJudge judge = CreateJudge();
        judge.Advance(0.5m);

        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.None, result);
    }
}
