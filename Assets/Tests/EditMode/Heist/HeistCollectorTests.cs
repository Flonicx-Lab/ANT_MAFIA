using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 수금개미가 어느 구역에서도 떨어지는 돈에 뒤처지지 않고, 더 살 까닭이 남는지 지킨다.
public class HeistCollectorTests
{
    private const int RunCount = 12;
    private const int StageCount = 5;
    private const int WindowMoments = 100; // 10초다

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
    }

    // 줍는 속도를 최근 10초의 수입으로 나눈다. 1보다 작으면 돈이 바닥에 쌓인다.
    private List<double>[] MeasureKeepUp()
    {
        List<double>[] ratios = Enumerable.Range(0, StageCount).Select(_ => new List<double>()).ToArray();

        for (int seed = 1; seed <= RunCount; seed++)
        {
            HeistManager heist = new(_prices, new Random(seed));
            HeistAutoPlayer player = new(_prices, heist, HeistPlayStyle.Promotes);
            Queue<decimal> dropped = new();
            player.Shopping += shopped =>
            {
                decimal total = shopped.Money.DroppedAmount;
                dropped.Enqueue(total);

                if (dropped.Count <= WindowMoments)
                {
                    return;
                }

                double income = (double)(total - dropped.Dequeue()) * 10d / WindowMoments;

                if (income > 0d && shopped.Shop.Levels.GetCount(HeistPurchase.Collector) > 0)
                {
                    ratios[shopped.Zone.StageIndex].Add((double)shopped.Money.CollectRate / income);
                }
            };
            player.Play(1800d);
        }

        return ratios;
    }

    [Test]
    public void CollectorKeepsUpInEveryStage()
    {
        List<double>[] ratios = MeasureKeepUp();

        for (int stage = 1; stage < StageCount; stage++)
        {
            ratios[stage].Sort();
            double median = ratios[stage][ratios[stage].Count / 2];
            double lowest = ratios[stage][ratios[stage].Count / 10];
            TestContext.WriteLine($"{stage + 1}구역 가운데 {median:0.00} 아래 10% {lowest:0.00}");

            Assert.That(median, Is.GreaterThanOrEqualTo(1.1));
            Assert.That(lowest, Is.GreaterThanOrEqualTo(0.9));
        }
    }

    [Test]
    public void MoreCollectorsAndTrainingPickFaster()
    {
        const decimal Income = 100m;
        CrewLevels levels = new(_prices.Purchases);
        CrewStats stats = new(_prices, levels, new BlackMarket(_prices.ShopItems, new Turf(_prices.Stages), new Random(1)),
            new Random(1), new CardLoadout(_prices.Tuning));
        Assert.That(stats.CalculateCollectRate(0m, Income), Is.Zero);

        levels.Add(HeistPurchase.Collector);
        decimal one = stats.CalculateCollectRate(0m, Income);
        levels.Add(HeistPurchase.Collector);
        decimal two = stats.CalculateCollectRate(0m, Income);
        levels.Add(HeistPurchase.CollectorTraining);

        Assert.That(one, Is.EqualTo(120m));
        Assert.That(two, Is.EqualTo(135m));
        Assert.That(stats.CalculateCollectRate(0m, Income), Is.EqualTo(150m));
        Assert.That(stats.CalculateCollectRate(1000m, Income), Is.EqualTo(28m * 1000m * 1.8m), "남는 때는 표를 쓴다");
    }

    [Test]
    public void IncomeMeterForgetsMoneyAfterTenSeconds()
    {
        IncomeMeter meter = new();
        meter.Advance(50m, 0.1);
        Assert.That(meter.PerSecond, Is.EqualTo(5m));

        for (int i = 0; i < 95; i++)
        {
            meter.Advance(50m, 0.1);
        }

        Assert.That(meter.PerSecond, Is.EqualTo(5m));

        for (int i = 0; i < 20; i++)
        {
            meter.Advance(50m, 0.1);
        }

        Assert.That(meter.PerSecond, Is.Zero);
    }

    // 첫 구역에서 사도 제 일을 한다.
    [Test]
    public void StaffWorksFromFirstStage()
    {
        HeistManager heist = new(_prices, new Random(1));
        HeistSnapshot snapshot = heist.CreateSnapshot();
        snapshot.Balance = new Money(46000m);
        snapshot.Loots = Array.Empty<HeistLootSnapshot>();
        heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        double strength = heist.Ant.Stats.CalculateLiftStrength(heist.Ant.Ants[0]);

        Assert.That(heist.Shop.Buy(HeistPurchase.Errand), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Shop.Buy(HeistPurchase.Boss), Is.EqualTo(HeistFailure.None));
        heist.Advance(0.1);
        heist.Advance(0.1);

        Assert.That(heist.Loot.ErrandPlacedCount, Is.EqualTo(1));
        Assert.That(heist.Ant.Stats.CalculateLiftStrength(heist.Ant.Ants[0]), Is.GreaterThan(strength));
    }
}
