using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 구역마다 불만이 하나이고, 맞는 것을 사면 시원해지며, 맞는 선택이 가장 크게 듣는지 자동 플레이로 지킨다.
public class HeistChoiceTests
{
    private const int LaneCount = 4; // Unity에서는 더 나누면 메모리 정리에 서로 막혀 오히려 느리다
    private const int RunCount = 48;
    private const int SampleCount = 96; // 구역마다 떠 보는 순간의 수다
    private const int WindowMoments = 150; // 15초다
    private const int FeltMoments = 20; // 불만이 2초 이어져야 느낀 것으로 본다
    private const int SampleGapMoments = 200;
    private const int FirstMoments = 50; // 판을 열고 5초는 잴 것이 없다
    private const double FeltShare = 0.4; // 이만큼 막혀 있어야 불만을 풀려고 산 것이다
    private const double WorkSeconds = 40d;
    private const double NoOtherChoice = 0d;

    private static readonly string[] s_complaints = { "깨물기", "구멍", "깨물기", "걷기", "구멍" };

    // 구역의 불만을 푸는 물건이다. 간부로 합치기는 사는 것이 아니라 넣지 않는다.
    // 입이 커지면 한 번에 더 나르므로, 입 크기는 멀리 걷는 거리에서도 맞는 선택이다.
    private static readonly string[][] s_cures =
    {
        new[] { "Jaw", "Worker", "Crit" },
        new[] { "LeatherBag" },
        new[] { "Jaw", "Crit", "Mouth", "Soldier", "SoldierTraining", "SteelTeeth" },
        new[] { "Winged", "WingedTraining", "Walk", "WheelShoes", "SecondHole", "HoneyRoad", "Mouth" },
        new[] { "HoneyPot", "HoneyPotTraining" }
    };

    // 어느 구역에서든 사거나, 처음 한 마리가 늘 크게 듣는 것이라 구역의 답과 견주지 않는다.
    private static readonly string[] s_alwaysUseful = { "Errand", "Boss", "Collector" };

    private HeistAutoPlayer[] _players;
    private List<(int Seed, HeistSnapshot Snapshot)>[] _samples;

    [OneTimeSetUp]
    public void PlayRuns()
    {
        var runs = Enumerable.Range(1, RunCount).AsParallel().AsOrdered().WithDegreeOfParallelism(LaneCount)
            .Select(Play).ToArray();
        _players = runs.Select(run => run.Player).ToArray();
        _samples = Enumerable.Range(0, s_complaints.Length)
            .Select(stage => runs.SelectMany(run => run.Samples.Where(sample => sample.Snapshot.StageIndex == stage))
                .OrderBy(sample => sample.Seed * 7 % RunCount).Take(SampleCount).ToList())
            .ToArray();
    }

    private static (HeistAutoPlayer Player, List<(int Seed, HeistSnapshot Snapshot)> Samples) Play(int seed)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistAutoPlayer player = new(prices, new HeistManager(prices, new Random(seed)), HeistPlayStyle.Bottleneck);
        List<(int, HeistSnapshot)> samples = new();
        int felt = 0;
        int[] nextMoments = new int[s_complaints.Length];

        player.Shopping += heist =>
        {
            int stage = heist.Zone.StageIndex;
            int moment = player.Moments.Count;
            felt = player.Moments[moment - 1].Bottleneck == s_complaints[stage] ? felt + 1 : 0;
            bool canSample = heist.Loot.UnlockedLoot != LootKind.Moon && !heist.Card.Deck.IsChoosing;

            if (canSample && felt >= FeltMoments && moment >= nextMoments[stage])
            {
                nextMoments[stage] = moment + SampleGapMoments;
                samples.Add((seed, heist.CreateSnapshot()));
            }
        };
        player.Play(1800d);

        return (player, samples);
    }

    // 하나를 거저 준 판과 그대로인 판의 40초 수입을 견준다. 살 수 없는 순간은 null이다.
    private static double? MeasureGain(string choice, (int Seed, HeistSnapshot Snapshot) sample)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistManager plain = HeistManager.Restore(prices, new Random(sample.Seed), sample.Snapshot);
        HeistManager gifted = HeistManager.Restore(prices, new Random(sample.Seed), sample.Snapshot);

        if (!TryGive(prices, gifted, choice))
        {
            return null;
        }

        double before = (double)new HeistAutoPlayer(prices, plain, HeistPlayStyle.Bottleneck).Work(WorkSeconds);
        double after = (double)new HeistAutoPlayer(prices, gifted, HeistPlayStyle.Bottleneck).Work(WorkSeconds);

        return before > 0d ? after / before : null;
    }

    private static bool TryGive(HeistPriceTable prices, HeistManager heist, string choice)
    {
        if (Enum.TryParse(choice, out HeistPurchase purchase))
        {
            prices.Purchases[purchase].FirstCost = 0m;

            return heist.Shop.Buy(purchase) == HeistFailure.None;
        }

        ShopItemSpec spec = prices.ShopItems.First(item => item.Item.ToString() == choice);
        spec.FirstCost = 0m;

        return heist.Shop.Market.FindOffer(spec.Category) == spec.Item
            && heist.Shop.BuyShopItem(spec.Category) == HeistFailure.None;
    }

    private IEnumerable<string> ListChoices(int stage)
    {
        HeistPriceTable prices = HeistTestPrices.Create();

        return prices.Purchases.Where(pair => pair.Value.StageIndex <= stage).Select(pair => pair.Key.ToString())
            .Concat(prices.ShopItems.Where(item => item.StageIndex <= stage).Select(item => item.Item.ToString()));
    }

    // 표본의 5분의 1도 살 수 없는 것은 그 구역의 선택으로 치지 않는다.
    private Dictionary<string, double> MeasureChoices(int stage)
    {
        return ListChoices(stage).AsParallel().WithDegreeOfParallelism(LaneCount)
            .Select(choice => (choice, gains: _samples[stage].Select(sample => MeasureGain(choice, sample))
                .Where(gain => gain.HasValue).ToList()))
            .Where(result => result.gains.Count * 5 >= _samples[stage].Count)
            .ToDictionary(result => result.choice, result => result.gains.Average().Value - 1d);
    }

    // 판을 연 지 15초가 안 됐으면 있는 만큼만 잰다.
    private static double MeasureShare(HeistAutoPlayer player, int start, int end, string bottleneck)
    {
        int first = Math.Max(0, start);

        return player.Moments.Skip(first).Take(end - first).Count(moment => moment.Bottleneck == bottleneck)
            / (double)(end - first);
    }

    [Test]
    public void EveryStageHasItsOwnComplaint([Range(0, 4)] int stage)
    {
        var shares = _players.SelectMany(player => player.Moments).Where(moment => moment.StageIndex == stage)
            .GroupBy(moment => moment.Bottleneck).OrderByDescending(group => group.Count())
            .Select(group => (group.Key, Count: group.Count())).ToList();
        TestContext.WriteLine(string.Join(", ", shares));

        Assert.That(shares[0].Key, Is.EqualTo(s_complaints[stage]));
    }

    // 다섯 번으로 나눠 사므로 한 번이 아니라 구역을 통틀어 본다. 같은 구역에서 산 덕에 버는 돈이 두 배를 넘는다.
    // 마지막 구역은 1분이 안 되고, 수금개미가 들어설 때부터 돈을 남기지 않아 조금만 는다.
    [Test]
    public void ThingsBoughtInStageMakeItEasier([Range(0, 4)] int stage)
    {
        double arriving = 0d;
        double leaving = 0d;

        foreach (HeistAutoPlayer player in _players)
        {
            int start = player.Moments.Count(moment => moment.StageIndex < stage);
            int end = player.Moments.Count(moment => moment.StageIndex <= stage);
            arriving += (double)player.MeasureIncome(start + WindowMoments, WindowMoments * 0.1);
            leaving += (double)player.MeasureIncome(end - 1, WindowMoments * 0.1);
        }

        TestContext.WriteLine($"들어섰을 때보다 {leaving / arriving:0.0}배");

        Assert.That(leaving, Is.GreaterThan(arriving * (stage == s_complaints.Length - 1 ? 1.1 : 2d)));
    }

    // 막힌 곳을 뚫는 것이 가장 큰 이득이다. 안 맞는 선택도 헛되지는 않되 뒤진다.
    [Test]
    public void FittingChoiceHelpsMost([Range(0, 4)] int stage)
    {
        Dictionary<string, double> gains = MeasureChoices(stage);
        TestContext.WriteLine(string.Join(", ", gains.OrderByDescending(pair => pair.Value)
            .Select(pair => $"{pair.Key} {pair.Value:P0}")));
        double best = gains.Where(pair => s_cures[stage].Contains(pair.Key)).Max(pair => pair.Value);
        double bestOther = gains.Where(pair => !s_cures[stage].Contains(pair.Key)
                && !s_alwaysUseful.Contains(pair.Key)).Select(pair => pair.Value).DefaultIfEmpty(NoOtherChoice).Max();

        Assert.That(best, Is.GreaterThan(0.15));
        Assert.That(bestOther, Is.LessThan(best));
        Assert.That(gains.Values.Min(), Is.GreaterThan(-0.05), "손해가 나는 선택이 있다");
    }

    // 산 것을 써 볼 시간이 남아야 산 까닭이 있다. 가장 비싼 부두목이 가장 늦다.
    [Test]
    public void FirstPurchaseLeavesTimeToUse()
    {
        var secondsLeft = _players.SelectMany(player => player.Purchases.GroupBy(purchase => purchase.Choice)
                .Select(group => (group.Key, Left: (player.Moments.Count - group.First().Moment) * 0.1)))
            .GroupBy(first => first.Key, first => first.Left)
            .ToDictionary(group => group.Key, group => group.Average());
        TestContext.WriteLine(string.Join(", ", secondsLeft.OrderBy(pair => pair.Value).Take(5)));

        Assert.That(secondsLeft.Values.Min(), Is.GreaterThan(30d));
    }

    // 꿀단지개미는 파는 구역을 떠나기 전에 사게 되고, 사기 전 15초보다 산 뒤 15초에 굴 앞이 덜 막힌다.
    [Test]
    public void HoneyPotIsBoughtInTimeAndClearsQueue()
    {
        int openStage = HeistTestPrices.Create().Purchases[HeistPurchase.HoneyPot].StageIndex;
        var firsts = _players.Select(player => (Player: player,
            At: player.Purchases.First(buy => buy.Choice == nameof(HeistPurchase.HoneyPot)).Moment)).ToList();
        double before = firsts.Average(first =>
            MeasureShare(first.Player, first.At - WindowMoments, first.At, "구멍"));
        double after = firsts.Average(first =>
            MeasureShare(first.Player, first.At, first.At + WindowMoments, "구멍"));
        int inTime = firsts.Count(first => first.Player.Moments[first.At - 1].StageIndex == openStage);
        TestContext.WriteLine($"제때 {inTime}판, 사기 전 {before:P0}, 산 뒤 {after:P0}");

        Assert.That(inTime, Is.GreaterThanOrEqualTo(RunCount * 3 / 4));
        Assert.That(after, Is.LessThan(before * 0.66));
    }

    // 훈련은 그 개미를 산 뒤에야 보이므로 세지 않는다.
    [Test]
    public void FewNewThingsOpenAtEachStage([Range(0, 4)] int stage)
    {
        HeistPriceTable prices = HeistTestPrices.Create();

        // 규칙 칸은 한 번에 하나만 뽑아 보이므로 하나로 센다.
        int count = prices.Purchases.Count(pair => pair.Value.StageIndex == stage
                && CrewLevels.FindTrainee(pair.Key) == null)
            + prices.ShopItems.Count(item => item.Category != ShopCategory.Rule && item.StageIndex == stage)
            + (prices.ShopItems.Any(item => item.Category == ShopCategory.Rule && item.StageIndex == stage) ? 1 : 0);

        Assert.That(count, Is.LessThanOrEqualTo(6));
    }
}
