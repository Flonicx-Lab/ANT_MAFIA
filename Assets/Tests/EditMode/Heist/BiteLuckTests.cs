using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 깨물기에 난 행운이 값과 짐을 바꾸지 않고, 구멍까지 물고 걷는 개미에게만 표시되는지 확인한다.
public class BiteLuckTests
{
    private const double StepSeconds = 0.05d;

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp() => _prices = HeistTestPrices.Create();

    [Test]
    public void 급소를_물면_큰_덩어리로_표시한다()
    {
        HeistManager heist = Open(LootKind.Watermelon, false, 20);

        Assert.That(CollectLuck(heist), Is.EquivalentTo(new[] { BiteLuck.Big }));
    }

    [Test]
    public void 급소를_사지_않으면_행운이_없다()
    {
        HeistManager heist = Open(LootKind.Watermelon, false, 0);

        Assert.That(CollectLuck(heist), Is.EquivalentTo(new[] { BiteLuck.None }));
    }

    [Test]
    public void 황금_장물의_조각은_행운으로_치지_않는다()
    {
        HeistManager heist = Open(LootKind.Watermelon, true, 20);

        Assert.That(CollectLuck(heist), Is.EquivalentTo(new[] { BiteLuck.None }));
    }

    [Test]
    public void 황금_조각은_값이_늘었을_때만_표시한다()
    {
        _prices.Tuning.CardGoldChance = 1d;
        CardLoadout cards = new(_prices.Tuning);
        CrewStats stats = new(_prices, new CrewLevels(_prices.Purchases),
            HeistTestPrices.CreateMarket(_prices, new Random(1)), new Random(1), cards);
        Loot loot = new(new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }, 0);
        LootSpec spec = _prices.Loots[(int)LootKind.Donut];

        stats.CalculateCargoAmount(2, loot, spec, out bool isGoldenWithoutCard);
        cards.Add(CardKind.GoldPiece);
        stats.CalculateCargoAmount(2, loot, spec, out bool isGoldenWithCard);

        Assert.IsFalse(isGoldenWithoutCard);
        Assert.IsTrue(isGoldenWithCard);
    }

    private static HashSet<BiteLuck> CollectLuck(HeistManager heist)
    {
        HashSet<BiteLuck> lucks = new();

        for (double elapsed = 0d; elapsed < 45d; elapsed += StepSeconds)
        {
            heist.Advance(StepSeconds);
            lucks.UnionWith(heist.Ant.Ants.Where(ant => ant.State == AntState.Carrying).Select(ant => ant.Luck));
        }

        return lucks;
    }

    // 급소 단계가 20이면 반드시 급소를 문다.
    private HeistManager Open(LootKind kind, bool isGolden, int critCount)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 2;
        snapshot.UnlockedLoot = kind;
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.Crit, critCount } };
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = kind, RemainingPieces = 100_000, IsGolden = isGolden }
        };

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }
}
