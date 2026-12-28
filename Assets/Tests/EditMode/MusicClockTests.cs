using System;
using NUnit.Framework;

// 음악의 재생 위치로 박자를 맞추는 계산이 들리는 박자를 벗어나지 않는지 확인한다.
public class MusicClockTests
{
    private const double Interval = 0.952d;
    private const double Block = 0.0213d;
    private const double Latency = 0.064d;

    private static MusicClock CreateClock() => new(0.5d, Interval, Block, Latency);

    [Test]
    public void 튼_자리에서_모여드는_시간이_지나면_누를_박자가_들린다()
    {
        MusicClock clock = CreateClock();

        double start = clock.FindStart(2.152d);
        double beats = (start + 2.152d - Latency - 0.5d) / Interval;

        Assert.GreaterOrEqual(start, 0d);
        Assert.Less(start, Interval);
        Assert.AreEqual(Math.Round(beats), beats, 0.000001d);
    }

    // 위치는 덩어리마다 한 번 바뀌고, 프레임은 들쭉날쭉하며 한 번 크게 밀린다.
    [Test]
    public void 프레임이_밀려도_원과_들리는_박자의_차이가_0_02초_안이다()
    {
        MusicClock clock = CreateClock();
        var random = new Random(1);
        double start = clock.FindStart(2.152d);
        var judge = new BeatJudge(1.2m, (decimal)Interval, 0.2m, 100);
        double now = 0d;

        for (int i = 0; i < 1500; i++)
        {
            double delta = i == 700 ? 0.4d : 0.008d + (random.NextDouble() * 0.02d);
            now += delta;
            double heard = start + now - Latency;
            judge.Advance((decimal)Math.Min(delta, 0.333d));
            clock.Follow(start + (Math.Floor(now / Block) * Block), delta);
            judge.Align((decimal)clock.CalculateDrift((double)judge.SecondsToCenter));

            double beats = (heard + (double)judge.SecondsToCenter - 0.5d) / Interval;
            Assert.Less(Math.Abs(beats - Math.Round(beats)) * Interval, 0.02d);
        }
    }

    [Test]
    public void 원이_줄어드는_중에는_크게_앞당기지_않고_미룬다()
    {
        var judge = new BeatJudge(1m, 1m, 0.15m, 3);
        judge.Advance(1.5m);

        judge.Align(0.4m);

        Assert.AreEqual(1.1m, judge.SecondsToCenter);
    }

    [Test]
    public void 원이_보이기_전에는_앞당겨_기다리는_시간을_늘리지_않는다()
    {
        var judge = new BeatJudge(1m, 1m, 0.15m, 3);

        judge.Align(0.4m);

        Assert.AreEqual(1.6m, judge.SecondsToCenter);
    }
}
