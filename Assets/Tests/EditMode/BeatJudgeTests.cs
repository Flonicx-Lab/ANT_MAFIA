using NUnit.Framework;

// 박자 판정이 확정 스펙의 성공 범위, 실패 되돌림, 도착 규칙을 지키는지 확인한다.
public class BeatJudgeTests
{
    [Test]
    public void 중심_0_15초_안의_입력은_성공이고_두_칸_전진한다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(2.15m);

        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.Success, result);
        Assert.AreEqual(2, judge.Cells);
    }

    [Test]
    public void 중심에서_0_16초_벗어난_입력은_실패하고_칸이_0이_된다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(2m);
        judge.Press();
        judge.Advance(1.16m);

        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.Failed, result);
        Assert.AreEqual(0, judge.Cells);
    }

    [Test]
    public void 입력_없이_박자_범위가_끝나면_실패한다()
    {
        BeatJudge judge = new BeatJudge();

        BeatResult result = judge.Advance(2.5m);

        Assert.AreEqual(BeatResult.Failed, result);
        Assert.AreEqual(0, judge.Cells);
    }

    [Test]
    public void 연속_세_번_성공하면_도착을_한_번만_알린다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(2m);
        judge.Press();
        judge.Advance(1m);
        judge.Press();
        judge.Advance(1m);

        BeatResult arrived = judge.Press();
        BeatResult again = judge.Press();

        Assert.AreEqual(BeatResult.Arrived, arrived);
        Assert.AreEqual(BeatResult.None, again);
        Assert.AreEqual(6, judge.Cells);
    }

    [Test]
    public void 박자마다_첫_입력만_판정하므로_연타로_실패를_성공으로_바꿀_수_없다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(2.3m);
        BeatResult first = judge.Press();

        judge.Advance(0.2m);
        BeatResult second = judge.Press();

        Assert.AreEqual(BeatResult.Failed, first);
        Assert.AreEqual(BeatResult.None, second);
        Assert.AreEqual(0, judge.Cells);
    }

    [Test]
    public void 실패하면_합류부터_다시_시작해_첫_박자_중심이_2초_뒤에_온다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(2.5m);

        judge.Advance(2m);
        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.Success, result);
    }

    [Test]
    public void 첫_박자_범위가_열리기_전의_입력은_판정하지_않는다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(0.5m);

        BeatResult result = judge.Press();

        Assert.AreEqual(BeatResult.None, result);
        Assert.AreEqual(0, judge.Cells);
    }

    [Test]
    public void 도착한_뒤에는_시간이_흘러도_입력을_무시한다()
    {
        BeatJudge judge = new BeatJudge();
        judge.Advance(2m);
        judge.Press();
        judge.Advance(1m);
        judge.Press();
        judge.Advance(1m);
        judge.Press();

        BeatResult result = judge.Advance(5m);

        Assert.AreEqual(BeatResult.None, result);
        Assert.AreEqual(6, judge.Cells);
    }
}
