using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 종류마다 진짜 장물이 하나씩, 늦지 않게 나오는지 확인한다.
public class TreasureDrawTests
{
    private static int FindFirst(LootKind kind, int seed)
    {
        TreasureDraw draw = new(new Random(seed));

        return Enumerable.Range(1, 10).First(_ => draw.Draw(kind, false));
    }

    [TestCase(LootKind.Sugar, new[] { 2, 3, 4 })]
    [TestCase(LootKind.Donut, new[] { 2, 3, 4 })]
    [TestCase(LootKind.Watermelon, new[] { 2, 3 })]
    [TestCase(LootKind.Car, new[] { 1, 2 })]
    public void TreasureComesAtRandomButNeverLate(LootKind kind, int[] expected)
    {
        IEnumerable<int> turns = Enumerable.Range(1, 60).Select(seed => FindFirst(kind, seed)).Distinct();

        Assert.That(turns, Is.EquivalentTo(expected));
    }

    [Test]
    public void OneTreasureAtATimeAndLostOneComesBackAtOnce()
    {
        TreasureDraw draw = new(new Random(1));

        Assert.That(Enumerable.Range(0, 10).Any(_ => draw.Draw(LootKind.Sugar, true)), Is.False);
        Assert.That(draw.Draw(LootKind.Sugar, false), Is.True);
    }

    [Test]
    public void StolenKindAndMoonAreNeverDrawn()
    {
        TreasureDraw draw = new(new Random(1));
        draw.MarkStolen(LootKind.Sugar);

        Assert.That(Enumerable.Range(0, 10).Any(_ => draw.Draw(LootKind.Sugar, false)), Is.False);
        Assert.That(Enumerable.Range(0, 10).Any(_ => draw.Draw(LootKind.Moon, false)), Is.False);
    }

    [Test]
    public void ReopenedRunKeepsCounting()
    {
        TreasureDraw draw = new(new Random(1));
        draw.Restore(new Dictionary<LootKind, int> { { LootKind.Sugar, 3 } });

        Assert.That(draw.Draw(LootKind.Sugar, false), Is.True);
    }
}
