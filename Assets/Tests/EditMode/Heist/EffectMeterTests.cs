using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 값표에 적는 산 뒤 값이 실제로 산 뒤의 값과 같은지 모든 강화와 단계에서 확인한다.
public class EffectMeterTests
{
    private const double StepSeconds = 0.01;
    private const double Tolerance = 0.000001;

    private static readonly HeistPurchase[] s_purchases = (HeistPurchase[])Enum.GetValues(typeof(HeistPurchase));

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드가 수치를 바꾸거나 판을 멈추지 않게 한다
    }

    private HeistManager Open(Action<HeistSnapshot> change = null)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = _prices.Stages.Count - 1;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.Balance = new Money(1_000_000_000m);
        snapshot.Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Car, RemainingPieces = 1200 } };
        snapshot.Ants = new[] { snapshot.Ants[0] };
        change?.Invoke(snapshot);

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }

    private static void SetLevel(HeistSnapshot snapshot, HeistPurchase purchase, int level)
    {
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { purchase, level } };
    }

    private static double CountSeconds(HeistManager heist, Func<bool> isGoing)
    {
        int steps = 0;

        while (isGoing() && steps < 100000)
        {
            heist.Advance(StepSeconds);
            steps++;
        }

        return steps * StepSeconds;
    }

    private IEnumerable<int> ListLevels(HeistPurchase purchase) => Enumerable.Range(0, _prices.Purchases[purchase].MaxCount);

    [Test]
    public void EveryPurchaseChangesExactlyAsItsTagSays([ValueSource(nameof(s_purchases))] HeistPurchase purchase)
    {
        HeistManager heist = Open();
        EffectMeter meter = new(heist, _prices);
        HeistPurchase? trainee = CrewLevels.FindTrainee(purchase);

        if (trainee.HasValue)
        {
            heist.Shop.Buy(trainee.Value); // 훈련은 그 개미가 있어야 산다
        }

        for (int level = 0; level < _prices.Purchases[purchase].MaxCount; level++)
        {
            (double now, double next) = meter.Compare(purchase);

            Assert.That(meter.Measure(purchase), Is.EqualTo(now), "재는 것만으로 산 수가 바뀌면 안 된다");
            Assert.That(next, Is.Not.EqualTo(now), "사도 그대로인 단계가 있다");
            Assert.That(heist.Shop.Buy(purchase), Is.EqualTo(HeistFailure.None));
            Assert.That(meter.Measure(purchase), Is.EqualTo(next).Within(Tolerance), $"{purchase} {level + 1}단계");
        }
    }

    // 최대 단계가 더 높던 가격표로 산 판도 지금 최대만큼만 빨라야 한다.
    [TestCase(HeistPurchase.Jaw)]
    [TestCase(HeistPurchase.Walk)]
    public void LevelsBoughtBeyondMaximumDoNotSpeedUpMore(HeistPurchase purchase)
    {
        int maxCount = _prices.Purchases[purchase].MaxCount;
        HeistManager atMaximum = Open(snapshot => SetLevel(snapshot, purchase, maxCount));
        HeistManager beyond = Open(snapshot => SetLevel(snapshot, purchase, maxCount + 6));

        Assert.That(new EffectMeter(beyond, _prices).Measure(purchase),
            Is.EqualTo(new EffectMeter(atMaximum, _prices).Measure(purchase)).Within(Tolerance));
    }

    [TestCase(ShopCategory.Equipment)]
    [TestCase(ShopCategory.Map)]
    [TestCase(ShopCategory.Rule)]
    public void EveryShopItemChangesExactlyAsItsRowSays(ShopCategory category)
    {
        HeistManager heist = Open();
        EffectMeter meter = new(heist, _prices);

        while (heist.Shop.Market.FindOffer(category) is ShopItem item)
        {
            double next = meter.Compare(item).Next;

            Assert.That(heist.Shop.BuyShopItem(category), Is.EqualTo(HeistFailure.None));
            Assert.That(meter.Compare(item).Now, Is.EqualTo(next).Within(Tolerance), $"{item}");
        }
    }

    // 아래는 계산식이 아니라 개미가 움직인 시간과 양을 잰다.
    [Test]
    public void AntBitesAsLongAsTagSays()
    {
        foreach (int level in ListLevels(HeistPurchase.Jaw))
        {
            HeistManager heist = Open(snapshot => SetLevel(snapshot, HeistPurchase.Jaw, level + 1));
            ColonyAnt ant = heist.Ant.Ants[0];
            CountSeconds(heist, () => ant.State != AntState.Biting);

            Assert.That(CountSeconds(heist, () => ant.State == AntState.Biting),
                Is.EqualTo(new EffectMeter(heist, _prices).Measure(HeistPurchase.Jaw)).Within(StepSeconds * 2));
        }
    }

    [Test]
    public void AntWalksAsLongAsTagSays()
    {
        foreach (int level in ListLevels(HeistPurchase.Walk))
        {
            HeistManager heist = Open(snapshot => SetLevel(snapshot, HeistPurchase.Walk, level + 1));
            ColonyAnt ant = heist.Ant.Ants[0];
            CountSeconds(heist, () => ant.State != AntState.Carrying);
            double carry = CountSeconds(heist, () => ant.State == AntState.Carrying);
            CountSeconds(heist, () => ant.State != AntState.Returning);
            double back = CountSeconds(heist, () => ant.State == AntState.Returning);

            Assert.That(carry + back,
                Is.EqualTo(new EffectMeter(heist, _prices).Measure(HeistPurchase.Walk)).Within(StepSeconds * 4));
        }
    }

    [Test]
    public void AntCarriesAsManyPiecesAsTagSays()
    {
        foreach (int level in ListLevels(HeistPurchase.Mouth))
        {
            HeistManager heist = Open(snapshot => SetLevel(snapshot, HeistPurchase.Mouth, level + 1));
            ColonyAnt ant = heist.Ant.Ants[0];
            CountSeconds(heist, () => ant.State != AntState.Carrying);

            Assert.That(ant.CargoPieces, Is.EqualTo(new EffectMeter(heist, _prices).Measure(HeistPurchase.Mouth)));
        }
    }

    [Test]
    public void HoleTakesAsManyAntsAsTagSays()
    {
        const HeistPurchase purchase = HeistPurchase.HoneyPot;
        const double MeasuredSeconds = 20d;
        _prices.Stages[4].WalkSeconds = 0.01; // 줄이 끊기지 않게 한다
        _prices.Loots[(int)LootKind.Car].BiteSeconds = 0.01;
        _prices.Loots[(int)LootKind.Car].BiteSpots = 1000;

        foreach (int level in ListLevels(purchase))
        {
            HeistManager heist = Open(snapshot =>
            {
                SetLevel(snapshot, purchase, level + 1);
                snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], 60).ToArray();
                snapshot.Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Car, RemainingPieces = 100000 } };
            });
            CountSeconds(heist, () => heist.Ant.HoleQueue.Count < 40);
            decimal before = heist.Money.GroundMoney.Amount;

            for (double seconds = 0d; seconds < MeasuredSeconds; seconds += StepSeconds)
            {
                heist.Advance(StepSeconds);
            }

            decimal price = _prices.Loots[(int)LootKind.Car].PiecePrice;
            double perSecond = (double)((heist.Money.GroundMoney.Amount - before) / price) / MeasuredSeconds;

            Assert.That(perSecond, Is.EqualTo(new EffectMeter(heist, _prices).Measure(purchase)).Within(0.2));
        }
    }
}
