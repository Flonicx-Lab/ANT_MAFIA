using System;
using System.Collections.Generic;
using System.Linq;

// 여러 시험이 함께 보는 판을 씨앗마다 한 번만 끝까지 돌려 둔다. 같은 씨앗은 늘 같은 판이라 나눠 써도 된다.
public static class HeistRuns
{
    private const int LaneCount = 4; // Unity에서는 더 나누면 메모리 정리에 서로 막혀 오히려 느리다
    private const double LimitSeconds = 1800d;

    private static readonly Lazy<(HeistAutoPlayer Player, double? End)[]> s_payers =
        new(() => Play(32, HeistPlayStyle.Bottleneck, false));

    private static readonly Lazy<(HeistAutoPlayer Player, double? End)[]> s_loners =
        new(() => Play(32, HeistPlayStyle.Bottleneck, false, false));

    private static readonly Lazy<(HeistAutoPlayer Player, double? End)[]> s_fighters =
        new(() => Play(24, HeistPlayStyle.Bottleneck, true));

    private static readonly Lazy<(HeistAutoPlayer Player, double? End)[]> s_cheapest =
        new(() => Play(24, HeistPlayStyle.Cheapest, false));

    // 막힌 곳부터 사고 상납금을 낸다.
    public static IReadOnlyList<(HeistAutoPlayer Player, double? End)> Payers => s_payers.Value;

    // 막힌 곳부터 사지만 달 부하는 사지 않는다.
    public static IReadOnlyList<(HeistAutoPlayer Player, double? End)> Loners => s_loners.Value;

    // 막힌 곳부터 사고 총공격으로만 구역을 연다.
    public static IReadOnlyList<(HeistAutoPlayer Player, double? End)> Fighters => s_fighters.Value;

    // 싼 것부터 산다.
    public static IReadOnlyList<(HeistAutoPlayer Player, double? End)> Cheapest => s_cheapest.Value;

    private static (HeistAutoPlayer, double?)[] Play(int count, HeistPlayStyle style, bool neverPaysOwner,
        bool hiresHenchmen = true)
    {
        return Enumerable.Range(1, count).AsParallel().AsOrdered().WithDegreeOfParallelism(LaneCount)
            .Select(seed =>
            {
                HeistPriceTable prices = HeistTestPrices.Create();
                HeistAutoPlayer player = new(prices, new HeistManager(prices, new Random(seed)), style)
                {
                    NeverPaysOwner = neverPaysOwner,
                    HireOrder = hiresHenchmen ? HeistAutoPlayer.CheapestOrder : Array.Empty<Henchman>()
                };

                return (player, player.Play(LimitSeconds));
            }).ToArray();
    }
}
