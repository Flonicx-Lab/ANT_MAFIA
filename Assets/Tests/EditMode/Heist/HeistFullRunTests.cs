using System;
using System.Linq;
using NUnit.Framework;

// 화면 없이 한 판을 끝까지 돌려 확정 스펙의 완료 기준을 확인한다.
public class HeistFullRunTests
{
    private const double LimitSeconds = 1800;
    private const int LaneCount = 4; // Unity에서는 더 나누면 메모리 정리에 서로 막혀 오히려 느리다

    private const double DullLimitSeconds = 40; // 살 것도 벌어지는 일도 없으면 지루해지는 시간이다

    private double?[] _bottleneckSeconds; // 여러 시험이 견주는 기준이라 한 번만 돌린다
    private double[] _bottleneckDullSeconds;

    [OneTimeSetUp]
    public void PlayBottleneckRuns()
    {
        (double? End, double Dull)[] runs = PlayAll(32, seed => PlayDull(HeistPlayStyle.Bottleneck, seed));
        _bottleneckSeconds = runs.Select(run => run.End).ToArray();
        _bottleneckDullSeconds = runs.Select(run => run.Dull).ToArray();
    }

    // 판마다 따로 돌아 서로 건드리지 않으므로 함께 돌린다.
    private static T[] PlayAll<T>(int count, Func<int, T> play)
    {
        return Enumerable.Range(1, count).AsParallel().AsOrdered().WithDegreeOfParallelism(LaneCount)
            .Select(play).ToArray();
    }

    private static double? Play(HeistPlayStyle style, int seed, double limitSeconds = LimitSeconds)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistGame game = new(prices, new Random(seed));

        return new HeistAutoPlayer(prices, game, style).Play(limitSeconds);
    }

    private static (double? End, double Dull) PlayDull(HeistPlayStyle style, int seed)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistAutoPlayer player = new(prices, new HeistGame(prices, new Random(seed)), style);

        return (player.Play(LimitSeconds), player.LongestDullSeconds);
    }

    // 막힌 곳을 푸는 것만 빼고 사도 달을 판다.
    [Test]
    public void PlayerWhoBuysOnlyMisfitsStillSellsMoon()
    {
        double?[] seconds = PlayAll(16, seed => Play(HeistPlayStyle.Misfits, seed));
        TestContext.WriteLine($"안 맞는 것만 {seconds.Average()}");

        Assert.That(seconds, Has.None.Null);
    }

    // 총공격만 하는 사람도 상납금만 내는 사람과 비슷하게 끝나야 둘 다 고를 까닭이 있다.
    [Test]
    public void NeverPayingOwnerStaysCloseToPaying()
    {
        double?[] seconds = PlayAll(24, PlayWithoutPaying);
        double? paying = _bottleneckSeconds.Take(24).Average();
        TestContext.WriteLine($"상납금만 {paying}, 총공격만 {seconds.Average()}");

        Assert.That(seconds, Has.None.Null);
        Assert.That(seconds.Average() - paying, Is.InRange(-90d, 90d));
    }

    private static double? PlayWithoutPaying(int seed)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistGame game = new(prices, new Random(seed));

        return new HeistAutoPlayer(prices, game, HeistPlayStyle.Bottleneck) { NeverPaysOwner = true }.Play(LimitSeconds);
    }

    [Test]
    public void BottleneckPlayerIsNeverBored()
    {
        double? average = _bottleneckSeconds.Average();
        TestContext.WriteLine($"막힌 곳 {average}, 가장 긴 지루한 틈 {_bottleneckDullSeconds.Max()}");

        Assert.That(_bottleneckSeconds, Has.None.Null);
        AssertNeverBored(_bottleneckDullSeconds);
    }

    [Test]
    public void CheapestPlayerIsNeverBored()
    {
        (double? End, double Dull)[] runs = PlayAll(24, seed => PlayDull(HeistPlayStyle.Cheapest, seed));
        TestContext.WriteLine($"싼 것 {runs.Average(run => run.End)}, 가장 긴 지루한 틈 {runs.Max(run => run.Dull)}");

        Assert.That(runs.Select(run => run.End), Has.None.Null);
        AssertNeverBored(runs.Select(run => run.Dull).ToArray());
    }

    // 카드 운이 나쁜 판이 64판에 하나쯤 몇 초 넘으므로 한 판은 봐준다.
    private static void AssertNeverBored(double[] dullSeconds)
    {
        Assert.That(dullSeconds.Count(seconds => seconds > DullLimitSeconds), Is.LessThanOrEqualTo(1));
    }

    // 달을 연 뒤에는 누구나 남은 장물만 치우고 달에 매달려 판마다 앞뒤가 갈리므로, 여덟 판을 합쳐 견준다.
    [Test]
    public void CheapestPlayerFinishesLaterOnAverage()
    {
        double bottleneck = 0d;
        double cheapest = 0d;

        for (int seed = 1; seed <= 8; seed++)
        {
            bottleneck += Play(HeistPlayStyle.Bottleneck, seed) ?? LimitSeconds;
            cheapest += Play(HeistPlayStyle.Cheapest, seed) ?? LimitSeconds;
        }

        TestContext.WriteLine($"막힌 곳 {bottleneck / 8d}, 싼 것 {cheapest / 8d}");

        Assert.That(cheapest, Is.GreaterThan(bottleneck));
    }

    [Test]
    public void AntsOnlyPlayerFinishesFarLaterOnAverage()
    {
        double total = 0d;

        for (int seed = 1; seed <= 6; seed++)
        {
            total += Play(HeistPlayStyle.AntsOnly, seed) ?? LimitSeconds;
        }

        TestContext.WriteLine($"개미만 {total / 6d}");

        // 카드와 상납이 거저 힘을 주므로 개미만 사도 끝나지만, 막힌 곳을 뚫는 사람의 상한보다 한참 늦다.
        Assert.That(total / 6d, Is.GreaterThan(1080d));
    }

    // 총공격이 한쪽으로 크게 빠르거나 느리면 상납금과 견줄 까닭이 없다.
    [Test]
    public void AttackingWhenStrongerStaysCloseToPaying()
    {
        double? pays = _bottleneckSeconds.Take(24).Average();
        double?[] attacks = PlayAll(24, seed => Play(HeistPlayStyle.Attacks, seed));
        TestContext.WriteLine($"상납금 {pays}, 총공격 {attacks.Average()}");

        Assert.That(attacks, Has.None.Null);
        Assert.That(attacks.Average() - pays, Is.InRange(-90d, 90d));
    }

    // 빈칸을 비싼 수박으로 계속 채우면 늦지만 갇히지는 않는다.
    [Test]
    public void PlayerWhoKeepsFillingStillSellsMoon([Range(1, 8)] int seed)
    {
        double? seconds = Play(HeistPlayStyle.KeepsFilling, seed, 2700d);
        TestContext.WriteLine($"계속 채움 {seconds}");

        Assert.That(seconds, Is.Not.Null);
    }

    // 고치기 전에 달을 연 판은 심부름꾼이 수박을 맡고 있을 수 있다.
    [Test]
    public void SaveWithMoonAlreadyOpenedStillEnds()
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistGame opened = new(prices, new Random(1));
        HeistAutoPlayer player = new(prices, opened, HeistPlayStyle.KeepsFilling);

        for (int second = 0; second < LimitSeconds && opened.UnlockedLoot != LootKind.Moon; second++)
        {
            player.Play(1d);
        }

        HeistSnapshot snapshot = opened.CreateSnapshot();
        snapshot.ErrandLoot = LootKind.Watermelon;
        HeistGame game = HeistGame.Restore(prices, new Random(1), snapshot);

        Assert.That(game.UnlockedLoot, Is.EqualTo(LootKind.Moon));
        Assert.That(new HeistAutoPlayer(prices, game, HeistPlayStyle.KeepsFilling).Play(LimitSeconds), Is.Not.Null);
    }

    [Test]
    public void SameSeedAndInputGiveSameResult()
    {
        Assert.That(Play(HeistPlayStyle.Bottleneck, 3), Is.EqualTo(Play(HeistPlayStyle.Bottleneck, 3)));
    }
}
