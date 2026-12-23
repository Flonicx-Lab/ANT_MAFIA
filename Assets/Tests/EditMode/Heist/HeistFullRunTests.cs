using System;
using System.Linq;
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
    public void BottleneckPlayerSellsMoonAroundTenMinutes()
    {
        // 판마다 따로 돌아 서로 건드리지 않으므로 함께 돌린다.
        double?[] seconds = Enumerable.Range(1, 32).AsParallel().AsOrdered()
            .Select(seed => Play(HeistPlayStyle.Bottleneck, seed)).ToArray();
        double? average = seconds.Average();
        TestContext.WriteLine($"막힌 곳 {average}");

        Assert.That(seconds, Has.None.Null);

        // 카드에 따라 판마다 크게 갈려 여덟 판의 평균은 10초쯤 흔들리므로 서른두 판으로 본다.
        // 목표는 8분에서 12분이다.
        Assert.That(average, Is.InRange(480d, 720d));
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
        double?[] pays = Enumerable.Range(1, 24).AsParallel().AsOrdered()
            .Select(seed => Play(HeistPlayStyle.Bottleneck, seed)).ToArray();
        double?[] attacks = Enumerable.Range(1, 24).AsParallel().AsOrdered()
            .Select(seed => Play(HeistPlayStyle.Attacks, seed)).ToArray();
        TestContext.WriteLine($"상납금 {pays.Average()}, 총공격 {attacks.Average()}");

        Assert.That(attacks, Has.None.Null);
        Assert.That(attacks.Average() - pays.Average(), Is.InRange(-90d, 90d));
    }

    [Test]
    public void PlayerWhoKeepsFillingStillSellsMoon([Range(1, 8)] int seed)
    {
        double? seconds = Play(HeistPlayStyle.KeepsFilling, seed);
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
