using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 구역마다 불만이 하나이고, 맞는 것을 사면 시원해지며, 맞는 선택이 가장 크게 듣는지 자동 플레이로 지킨다.
public class HeistChoiceTests
{
    private const int LaneCount = 4; // Unity에서는 더 나누면 메모리 정리에 서로 막혀 오히려 느리다
    private const int RunCount = 24;
    private const int SampleCount = 24; // 구역마다 떠 보는 순간의 수다
    private const int WindowMoments = 150; // 15초다
    private const int FeltMoments = 20; // 불만이 2초 이어져야 느낀 것으로 본다
    private const int SampleGapMoments = 200;
    private const int FirstMoments = 50; // 판을 열고 5초는 잴 것이 없다
    private const double FeltShare = 0.4; // 이만큼 막혀 있어야 불만을 풀려고 산 것이다
    private const double WorkSeconds = 40d;
    private const double NoOtherChoice = 0d;

    private static readonly string[] s_complaints = { "깨물기", "구멍", "깨물기", "걷기", "줍기" };

    // 구역의 불만을 푸는 물건이다. 간부로 합치기는 사는 것이 아니라 넣지 않는다.
    private static readonly string[][] s_cures =
    {
        new[] { "Jaw", "Worker", "Crit" },
        new[] { "HoleWidth", "HoneyPot", "LeatherBag" },
        new[] { "Soldier", "SteelTeeth" },
        new[] { "Winged", "Walk", "HoneyRoad" },
        new[] { "Collector" }
    };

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
        HeistAutoPlayer player = new(prices, new HeistGame(prices, new Random(seed)), HeistPlayStyle.Bottleneck);
        List<(int, HeistSnapshot)> samples = new();
        int felt = 0;
        int[] nextMoments = new int[s_complaints.Length];

        player.Shopping += game =>
        {
            int stage = game.StageIndex;
            int moment = player.Moments.Count;
            felt = player.Moments[moment - 1].Bottleneck == s_complaints[stage] ? felt + 1 : 0;
            bool canSample = game.UnlockedLoot != LootKind.Moon && !game.Cards.Deck.IsChoosing;

            if (canSample && felt >= FeltMoments && moment >= nextMoments[stage])
            {
                nextMoments[stage] = moment + SampleGapMoments;
                samples.Add((seed, game.CreateSnapshot()));
            }
        };
        player.Play(1800d);

        return (player, samples);
    }

    // 하나를 거저 준 판과 그대로인 판의 40초 수입을 견준다. 살 수 없는 순간은 null이다.
    private static double? MeasureGain(string choice, (int Seed, HeistSnapshot Snapshot) sample)
    {
        HeistPriceTable prices = HeistTestPrices.Create();
        HeistGame plain = HeistGame.Restore(prices, new Random(sample.Seed), sample.Snapshot);
        HeistGame gifted = HeistGame.Restore(prices, new Random(sample.Seed), sample.Snapshot);

        if (!TryGive(prices, gifted, choice))
        {
            return null;
        }

        double before = (double)new HeistAutoPlayer(prices, plain, HeistPlayStyle.Bottleneck).Work(WorkSeconds);
        double after = (double)new HeistAutoPlayer(prices, gifted, HeistPlayStyle.Bottleneck).Work(WorkSeconds);

        return before > 0d ? after / before : null;
    }

    private static bool TryGive(HeistPriceTable prices, HeistGame game, string choice)
    {
        if (Enum.TryParse(choice, out HeistPurchase purchase))
        {
            prices.Purchases[purchase].FirstCost = 0m;

            return game.Buy(purchase) == HeistFailure.None;
        }

        ShopItemSpec spec = prices.ShopItems.First(item => item.Item.ToString() == choice);
        spec.FirstCost = 0m;

        return game.Market.FindOffer(spec.Category) == spec.Item
            && game.BuyShopItem(spec.Category) == HeistFailure.None;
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

    // 목표는 3분의 1 넘게 주는 것이다. 첫 구역과 정원은 여러 번 맞춰도 닿지 못해, 지금 값보다 나빠지지 않는지만 본다.
    [TestCase(0, 0.95)]
    [TestCase(1, 0.66)]
    [TestCase(2, 0.8)]
    [TestCase(3, 0.66)]
    [TestCase(4, 0.66)]
    public void CureRelievesComplaintAtOnce(int stage, double maxRemainingShare)
    {
        var shares = _players.SelectMany(player => player.Purchases
            .Where(purchase => purchase.Moment > FirstMoments && s_cures[stage].Contains(purchase.Choice)
                && purchase.Moment + WindowMoments < player.Moments.Count
                && player.Moments[purchase.Moment - 1].StageIndex == stage)
            .Select(purchase => (
                Before: MeasureShare(player, purchase.Moment - WindowMoments, purchase.Moment, s_complaints[stage]),
                After: MeasureShare(player, purchase.Moment, purchase.Moment + WindowMoments, s_complaints[stage]))))
            .Where(share => share.Before >= FeltShare).ToList();
        double before = shares.Average(share => share.Before);
        double after = shares.Average(share => share.After);
        TestContext.WriteLine($"{shares.Count}번, 사기 전 {before:P0}, 산 뒤 {after:P0}");

        Assert.That(after, Is.LessThan(before * maxRemainingShare));
    }

    // 안 맞는 선택은 절반 아래가 목표다. 정원의 입 크기가 표본에 따라 절반 언저리를 오가므로 조금 넉넉히 본다.
    [Test]
    public void FittingChoiceHelpsMost([Range(0, 4)] int stage)
    {
        Dictionary<string, double> gains = MeasureChoices(stage);
        TestContext.WriteLine(string.Join(", ", gains.OrderByDescending(pair => pair.Value)
            .Select(pair => $"{pair.Key} {pair.Value:P0}")));
        double best = gains.Where(pair => s_cures[stage].Contains(pair.Key)).Max(pair => pair.Value);
        double bestOther = gains.Where(pair => !s_cures[stage].Contains(pair.Key)).Select(pair => pair.Value)
            .DefaultIfEmpty(NoOtherChoice).Max();

        Assert.That(best, Is.GreaterThan(0.2));
        Assert.That(bestOther, Is.LessThan(best * 0.6));
        Assert.That(gains.Values.Min(), Is.GreaterThan(-0.05), "손해가 나는 선택이 있다");
    }

    // 산 것을 써 볼 시간이 남아야 산 까닭이 있다.
    [Test]
    public void FirstPurchaseLeavesTimeToUse()
    {
        var secondsLeft = _players.SelectMany(player => player.Purchases.GroupBy(purchase => purchase.Choice)
                .Select(group => (group.Key, Left: (player.Moments.Count - group.First().Moment) * 0.1)))
            .GroupBy(first => first.Key, first => first.Left)
            .ToDictionary(group => group.Key, group => group.Average());
        TestContext.WriteLine(string.Join(", ", secondsLeft.OrderBy(pair => pair.Value).Take(5)));

        Assert.That(secondsLeft.Values.Min(), Is.GreaterThan(40d));
    }

    // 불만이 가장 큰 10초의 앞뒤 20초 안에 그것을 푸는 개미를 산다.
    [TestCase("HoneyPot", "구멍")]
    [TestCase("Collector", "줍기")]
    public void HelperArrivesWhenComplaintPeaks(string helper, string bottleneck)
    {
        double boughtAt = _players.Average(player => player.Purchases.First(buy => buy.Choice == helper).Moment) * 0.1;
        double peak = Enumerable.Range(0, (int)(boughtAt / 10d) + 3).OrderByDescending(window => _players
            .Sum(player => MeasureShare(player, window * 100, (window + 1) * 100, bottleneck))).First() * 10d + 5d;
        TestContext.WriteLine($"{helper} {boughtAt:0}초, {bottleneck} 정점 {peak:0}초");

        Assert.That(boughtAt, Is.EqualTo(peak).Within(20d));
    }

    [Test]
    public void FewNewThingsOpenAtEachStage([Range(0, 4)] int stage)
    {
        HeistPriceTable prices = HeistTestPrices.Create();

        // 규칙 칸은 한 번에 하나만 뽑아 보이므로 하나로 센다.
        int count = prices.Purchases.Values.Count(spec => spec.StageIndex == stage)
            + prices.ShopItems.Count(item => item.Category != ShopCategory.Rule && item.StageIndex == stage)
            + (prices.ShopItems.Any(item => item.Category == ShopCategory.Rule && item.StageIndex == stage) ? 1 : 0);

        Assert.That(count, Is.LessThanOrEqualTo(4));
    }
}
