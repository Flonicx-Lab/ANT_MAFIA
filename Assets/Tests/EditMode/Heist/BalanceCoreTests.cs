using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 밸런스_핵심의 줄마다 하나씩 두어, 값이 바뀌어도 바뀌지 않아야 할 관계를 지킨다.
public class BalanceCoreTests
{
    private const int LaneCount = 4; // Unity에서는 더 나누면 메모리 정리에 서로 막혀 오히려 느리다
    private const int RunCount = 24;
    private const double LimitSeconds = 1800d;
    private const double IncomeWindowSeconds = 15d;
    private const double FeltChange = 0.1; // 숫자가 이만큼은 달라져야 산 티가 난다
    private const double FeltShare = 0.1; // 구역 시간의 이만큼은 막혀야 막힘으로 친다
    private const double SureLossRatio = 0.7;
    private const int StageCount = 5;

    private static readonly HeistPurchase[] s_frequentPurchases =
    {
        HeistPurchase.Worker, HeistPurchase.Jaw, HeistPurchase.Crit, HeistPurchase.Mouth, HeistPurchase.Walk,
        HeistPurchase.SoldierTraining, HeistPurchase.WingedTraining, HeistPurchase.CollectorTraining,
        HeistPurchase.HoneyPotTraining
    };

    // 심부름꾼과 부두목은 막힘을 푸는 물건이 아니라 손을 덜어 주는 직원이다.
    private static readonly HeistPurchase[] s_staff = { HeistPurchase.Errand, HeistPurchase.Boss };

    private static readonly Dictionary<string, string> s_complaintsByChoice = new()
    {
        ["Jaw"] = "깨물기", ["Crit"] = "깨물기", ["Mouth"] = "깨물기", ["Soldier"] = "깨물기",
        ["SoldierTraining"] = "깨물기", ["SteelTeeth"] = "깨물기",
        ["Walk"] = "걷기", ["Winged"] = "걷기", ["WingedTraining"] = "걷기", ["WheelShoes"] = "걷기",
        ["HoneyRoad"] = "걷기", ["SecondHole"] = "걷기", ["LeatherBag"] = "걷기",
        ["HoneyPot"] = "구멍", ["HoneyPotTraining"] = "구멍",
        ["Collector"] = "줍기", ["CollectorTraining"] = "줍기",
        ["HoleWidth"] = "들기", ["Slide"] = "들기"
    };

    private HeistPriceTable _prices;
    private HeistAutoPlayer[] _payers;
    private HeistAutoPlayer[] _fighters;

    [OneTimeSetUp]
    public void PlayRuns()
    {
        _payers = PlayAll(false);
        _fighters = PlayAll(true);
    }

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
    }

    private static HeistAutoPlayer[] PlayAll(bool neverPaysOwner)
    {
        return Enumerable.Range(1, RunCount).AsParallel().AsOrdered().WithDegreeOfParallelism(LaneCount)
            .Select(seed =>
            {
                HeistPriceTable prices = HeistTestPrices.Create();
                HeistGame game = new(prices, new Random(seed));
                HeistAutoPlayer player = new(prices, game, HeistPlayStyle.Bottleneck)
                {
                    NeverPaysOwner = neverPaysOwner
                };
                player.Play(LimitSeconds);

                return player;
            }).ToArray();
    }

    // 관계의 관계: 뚫은 덕에 다음 곳이 막힌다. 한 곳만 막히는 구역은 없다.
    [Test]
    public void OpeningOneBottleneckMakesNextOne([Range(0, 4)] int stage)
    {
        var moments = _payers.SelectMany(player => player.Moments).Where(moment => moment.StageIndex == stage).ToList();
        var felt = moments.GroupBy(moment => moment.Bottleneck)
            .Where(group => group.Count() >= moments.Count * FeltShare).Select(group => group.Key).ToList();

        Assert.That(felt.Count, Is.GreaterThanOrEqualTo(2), string.Join(", ", felt));
    }

    // 관계의 관계: 막힘이 없는데 팔지 않는다. 처음 파는 구역에서 그 막힘을 겪은 판이 절반을 넘는다.
    [Test]
    public void NothingIsSoldBeforeItsComplaintIsFelt()
    {
        foreach ((string choice, string complaint) in s_complaintsByChoice)
        {
            int stage = FindStage(choice);
            int feltCount = _payers.Count(player => player.Moments.Any(moment =>
                moment.StageIndex == stage && moment.Bottleneck == complaint));

            Assert.That(feltCount * 2, Is.GreaterThan(RunCount), choice);
        }
    }

    // 관계의 관계: 샀는데 티가 안 나는 단계는 팔지 않는다.
    [Test]
    public void EveryStepIsFelt()
    {
        HeistPurchase[] upgrades = _prices.Purchases.Keys.Except(s_staff)
            .Where(purchase => purchase is not (HeistPurchase.Worker or HeistPurchase.Soldier or HeistPurchase.Winged))
            .ToArray();

        foreach (HeistPurchase purchase in upgrades)
        {
            HeistGame game = OpenLastStage(CrewLevels.FindTrainee(purchase));
            EffectMeter meter = new(game, _prices);

            for (int i = 0; i < _prices.Purchases[purchase].MaxCount; i++)
            {
                (double now, double next) = meter.Compare(purchase);
                Assert.That(Math.Abs(next - now), Is.GreaterThanOrEqualTo(now * FeltChange), $"{purchase} {i + 1}");
                Assert.That(game.Buy(purchase), Is.EqualTo(HeistFailure.None));
            }
        }
    }

    // 내부: 같은 불편을 푸는 둘은 바꾸는 수치가 다르다. 이름만 다른 물건이 없다.
    [Test]
    public void NoTwoGoodsDoSameThing()
    {
        var marks = s_complaintsByChoice.Keys.Select(choice => (choice, mark: DescribeChange(choice))).ToList();

        foreach (var pair in marks)
        {
            Assert.That(pair.mark, Is.Not.Empty, pair.choice);
        }

        var twins = marks.GroupBy(pair => pair.mark).Where(group => group.Count() > 1)
            .Select(group => string.Join("=", group.Select(pair => pair.choice)));
        Assert.That(twins, Is.Empty);
    }

    // 외부: 값은 버는 시간으로 정한다. 자주 사는 것, 새 길을 여는 것, 상납금 차례로 길다.
    [Test]
    public void PriceTakesLongerInSameOrderAtEveryStage([Range(1, 4)] int stage)
    {
        double frequent = MeasurePriceSeconds(stage, choice => IsFrequent(choice));
        double newPath = MeasurePriceSeconds(stage, choice => !IsFrequent(choice));
        LootKind? goal = stage == StageCount - 1 ? LootKind.Moon : null;
        double tribute = FindMedian(_payers.SelectMany(player => player.Openings
            .Where(opening => opening.Loot == goal && player.Moments[opening.Moment - 1].StageIndex == stage
                && player.MeasureIncome(opening.Moment, IncomeWindowSeconds) > 0m)
            .Select(opening => (double)(opening.Cost / player.MeasureIncome(opening.Moment, IncomeWindowSeconds)))));
        TestContext.WriteLine($"자주 {frequent:0.0}초, 새 길 {newPath:0.0}초, 상납금 {tribute:0.0}초");

        Assert.That(newPath, Is.GreaterThan(frequent));
        Assert.That(tribute, Is.GreaterThan(newPath));
    }

    // 관계: 값은 곱으로 뛰고 힘은 그보다 천천히 는다.
    [Test]
    public void PriceGrowsFasterThanPower()
    {
        foreach (HeistPurchase purchase in s_frequentPurchases.Where(purchase => purchase != HeistPurchase.Worker))
        {
            HeistGame game = OpenLastStage(CrewLevels.FindTrainee(purchase));
            EffectMeter meter = new(game, _prices);
            game.Buy(purchase);
            (double now, double next) = meter.Compare(purchase);
            double growth = Math.Max(next / now, now / next);

            Assert.That((double)_prices.Purchases[purchase].CostGrowth, Is.GreaterThan(growth), purchase.ToString());
        }
    }

    // 경계: 들어선 순간에는 앞 구역 것을 모두 사고 간부로 합쳤어도 반드시 지고, 그 구역 것을 사면 이긴다.
    [Test]
    public void OwnerFallsOnlyToThingsBoughtInItsStage([Range(0, 3)] int stage)
    {
        int owner = _prices.Stages[stage + 1].OwnerStrength;
        int onArrival = MeasureStrongestCrew(stage - 1);
        int onLeaving = MeasureStrongestCrew(stage);
        TestContext.WriteLine($"들어선 순간 {onArrival}, 주인 {owner}, 다 산 뒤 {onLeaving}");

        Assert.That(onArrival, Is.LessThanOrEqualTo(owner * SureLossRatio));
        Assert.That(onLeaving, Is.GreaterThan(owner));
    }

    // 경계: 새 구역의 첫 장물은 앞 구역의 힘으로 깨물기에 버겁고, 그 구역의 물건이 그것을 푼다.
    [Test]
    public void NewLootIsHardUntilItsStageIsBought([Range(1, 3)] int stage)
    {
        double familiar = MeasureEatingSeconds(stage - 1, stage - 1);
        double onArrival = MeasureEatingSeconds(stage, stage - 1);
        double onLeaving = MeasureEatingSeconds(stage, stage);
        TestContext.WriteLine($"앞 장물 {familiar:0.0}초, 새 장물 {onArrival:0.0}초, 다 산 뒤 {onLeaving:0.0}초");

        Assert.That(onArrival, Is.GreaterThan(familiar * 1.5));
        Assert.That(onLeaving, Is.LessThan(onArrival * 0.65));
    }

    // 경계: 싸울 힘이 모이는 때와 상납금이 모이는 때가 비슷해야 고를 거리가 된다.
    [Test]
    public void FightingAndPayingTakeSimilarTime([Range(0, 3)] int stage)
    {
        double paying = MeasureStageSeconds(_payers, stage);
        double fighting = MeasureStageSeconds(_fighters, stage);
        TestContext.WriteLine($"상납금 {paying:0}초, 총공격 {fighting:0}초");

        Assert.That(fighting / paying, Is.InRange(0.6, 1.6));
    }

    // 암시장: 마지막 구역에서 처음 풀리는 물건이 없고, 저마다 다음 구역의 상납금보다 싸다.
    [Test]
    public void MarketGoodsAreCheaperThanNextTribute()
    {
        foreach (ShopItemSpec item in _prices.ShopItems)
        {
            Assert.That(item.StageIndex, Is.LessThan(StageCount - 1), item.Item.ToString());
            Assert.That(item.FirstCost, Is.LessThan(_prices.Stages[item.StageIndex + 1].ExpandCost),
                item.Item.ToString());
        }
    }

    // 꿀단지개미와 개미굴 확장은 다른 구역에서 처음 나온다.
    [Test]
    public void HoneyPotAndHoleWidthOpenApart()
    {
        Assert.That(_prices.Purchases[HeistPurchase.HoneyPot].StageIndex,
            Is.Not.EqualTo(_prices.Purchases[HeistPurchase.HoleWidth].StageIndex));
    }

    // 구역마다 새 장물을 통째로 넣을 만큼 개미굴을 넓힐 수 있다.
    [Test]
    public void HoleCanFitNewLootOfEveryStage([Range(0, 4)] int stage)
    {
        CrewLevels levels = BuyEverything(stage, out CrewStats stats);

        Assert.That(stats.FitsHole((LootKind)stage), Is.True);
        Assert.That(levels.GetCount(HeistPurchase.HoleWidth), Is.EqualTo(stage));
    }

    private static bool IsFrequent(string choice)
    {
        return Enum.TryParse(choice, out HeistPurchase purchase) && s_frequentPurchases.Contains(purchase);
    }

    private int FindStage(string choice)
    {
        return Enum.TryParse(choice, out HeistPurchase purchase)
            ? _prices.Purchases[purchase].StageIndex
            : _prices.ShopItems.First(item => item.Item.ToString() == choice).StageIndex;
    }

    // 그 구역에서 새로 열린 것만 센다. 앞 구역에서 미뤄 둔 것은 이미 싸져 있다.
    private double MeasurePriceSeconds(int stage, Predicate<string> isCounted)
    {
        List<double> seconds = new();

        foreach (HeistAutoPlayer player in _payers)
        {
            Dictionary<string, int> counts = new();

            foreach ((int moment, string choice, decimal cost) in player.Purchases)
            {
                int nth = counts[choice] = counts.GetValueOrDefault(choice) + 1;
                decimal income = player.MeasureIncome(moment, IncomeWindowSeconds);
                bool isNew = player.Moments[moment - 1].StageIndex == stage && FindOpenStage(choice, nth) == stage;

                if (isNew && income > 0m && isCounted(choice))
                {
                    seconds.Add((double)(cost / income));
                }
            }
        }

        return FindMedian(seconds);
    }

    private int FindOpenStage(string choice, int nth)
    {
        return Enum.TryParse(choice, out HeistPurchase purchase)
            ? _prices.Purchases[purchase].StageIndex + ((nth - 1) / _prices.Purchases[purchase].CountPerStage)
            : FindStage(choice);
    }

    private static double FindMedian(IEnumerable<double> numbers)
    {
        double[] sorted = numbers.OrderBy(number => number).ToArray();

        return sorted[sorted.Length / 2];
    }

    private static double MeasureStageSeconds(HeistAutoPlayer[] players, int stage)
    {
        return players.Average(player => player.Moments.Count(moment => moment.StageIndex == stage)) * 0.1;
    }

    // 다 사도 되는 돈을 쥐고 마지막 구역에 선 판이다. 훈련을 재려면 그 개미가 먼저 있어야 한다.
    private HeistGame OpenLastStage(HeistPurchase? hired)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = StageCount - 1;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.Balance = new Money(1000000000m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        if (hired.HasValue)
        {
            game.Buy(hired.Value);
        }

        return game;
    }

    // 그 구역까지 팔리는 것을 모두 산 개미단이다. 구역이 음수면 아무것도 사지 않았다.
    private CrewLevels BuyEverything(int stage, out CrewStats stats)
    {
        CrewLevels levels = new(_prices.Purchases);
        BlackMarket market = HeistTestPrices.CreateMarket(_prices, new Random(1));
        stats = new CrewStats(_prices, levels, market, new Random(1));

        foreach (HeistPurchase purchase in _prices.Purchases.Keys)
        {
            while (stage >= 0 && levels.CheckOffer(purchase, stage) == HeistFailure.None)
            {
                levels.Add(purchase);
            }
        }

        return levels;
    }

    // 간부는 다섯을 여섯 몫으로 만드니, 합칠 수 있는 만큼 모두 합친 힘이 가장 세다.
    private int MeasureStrongestCrew(int stage)
    {
        CrewLevels levels = BuyEverything(stage, out CrewStats stats);
        ColonyAnt capo = new(ColonyAntKind.Worker, 0d);
        capo.Promote();
        int workers = levels.GetCount(HeistPurchase.Worker);
        int capos = Math.Min(_prices.Tuning.CapoLimit, workers / _prices.Tuning.CapoMergeCount);
        int rest = _prices.Tuning.StartingWorkerCount + workers - (capos * _prices.Tuning.CapoMergeCount);

        return rest + (capos * stats.CalculateFightStrength(capo))
            + (levels.GetCount(HeistPurchase.Soldier)
                * stats.CalculateFightStrength(new ColonyAnt(ColonyAntKind.Soldier, 0d)))
            + (levels.GetCount(HeistPurchase.Winged)
                * stats.CalculateFightStrength(new ColonyAnt(ColonyAntKind.Winged, 0d)));
    }

    // 뜯을 자리마다 일개미가 붙어 하나를 다 뜯는 시간이다. 급소는 평균으로 친다.
    private double MeasureEatingSeconds(int lootIndex, int boughtStage)
    {
        BuyEverything(boughtStage, out CrewStats stats);
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);
        LootSpec loot = _prices.Loots[lootIndex];
        double critBonus = 1d + (stats.CritChance * (_prices.Tuning.CritMultiplier - 1));
        double biteCount = loot.Pieces / (stats.CalculateBiteAmount(worker) * critBonus * loot.BiteSpots);

        return biteCount * stats.CalculateBiteSeconds(worker, loot);
    }

    // 하나를 산 뒤 달라진 수치의 이름을 모은다. 같은 수치만 바꾸는 둘은 같은 물건이다.
    private string DescribeChange(string choice)
    {
        Dictionary<string, double> before = MeasureCrew(null);
        Dictionary<string, double> after = MeasureCrew(choice);

        return string.Join(", ", before.Keys.Where(key => Math.Abs(before[key] - after[key]) > 0.0001));
    }

    private Dictionary<string, double> MeasureCrew(string choice)
    {
        CrewLevels levels = new(_prices.Purchases);
        BlackMarket market = HeistTestPrices.CreateMarket(_prices, new Random(1));
        CrewStats stats = new(_prices, levels, market, new Random(1));
        bool isPurchase = Enum.TryParse(choice, out HeistPurchase purchase);
        levels.Add(HeistPurchase.Collector); // 훈련이 바꾸는 수치가 보이게 개미를 하나씩 둔다
        levels.Add(HeistPurchase.HoneyPot);

        if (isPurchase)
        {
            levels.Add(purchase);
        }

        if (!isPurchase && choice != null)
        {
            ShopItem item = Enum.Parse<ShopItem>(choice);
            market.Restore(new HeistSnapshot { CountsByItem = new Dictionary<ShopItem, int> { [item] = 1 } });
        }

        return MeasureNumbers(stats, levels, market);
    }

    private Dictionary<string, double> MeasureNumbers(CrewStats stats, CrewLevels levels, BlackMarket market)
    {
        ColonyAnt worker = new(ColonyAntKind.Worker, 0d);
        ColonyAnt soldier = new(ColonyAntKind.Soldier, 0d);
        ColonyAnt winged = new(ColonyAntKind.Winged, 0d);
        StageSpec stage = _prices.Stages[3];
        LootSpec car = _prices.Loots[3];

        return new Dictionary<string, double>
        {
            ["뜯는 시간"] = stats.CalculateBiteSeconds(worker, car),
            ["한 입"] = stats.CalculateBiteAmount(worker),
            ["장수 한 입"] = stats.CalculateBiteAmount(soldier),
            ["날개 한 입"] = stats.CalculateBiteAmount(winged),
            ["급소"] = stats.CritChance,
            ["함께 뜯기"] = stats.CalculateTeethPace(car.BiteSpots),
            ["배낭"] = stats.HasBag ? 1d : 0d,
            ["나르는 시간"] = stats.CalculateCarrySeconds(worker, stage, car),
            ["돌아오는 시간"] = stats.CalculateReturnSeconds(worker, stage),
            ["함께 걷기"] = stats.CalculateRoadPace(10),
            ["가까운 굴"] = stats.UsesSecondHole(LootKind.Car) ? 1d : 0d,
            ["받는 속도"] = stats.CalculateHoleRate(false),
            ["줍는 속도"] = (double)stats.CalculateCollectRate(100m),
            ["들어가는 크기"] = stats.FitsHole(LootKind.Donut) ? 1d : 0d,
            ["드는 시간"] = stats.CalculateLiftSeconds(stage, car),
            ["싸우는 힘"] = stats.CalculateFightStrength(soldier),
            ["장수 수"] = levels.GetCount(HeistPurchase.Soldier),
            ["날개 수"] = levels.GetCount(HeistPurchase.Winged),
            ["꿀단지 수"] = levels.GetCount(HeistPurchase.HoneyPot),
            ["수금 수"] = levels.GetCount(HeistPurchase.Collector)
        };
    }
}
