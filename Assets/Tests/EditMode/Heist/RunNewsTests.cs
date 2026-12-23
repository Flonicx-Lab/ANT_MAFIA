using System;
using System.Collections.Generic;
using NUnit.Framework;

public class RunNewsTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
    }

    [Test]
    public void StolenKinds_NothingLifted_IsEmpty()
    {
        var news = new RunNews(new HeistGame(_prices, new Random(1)));

        Assert.That(news.StolenKinds, Is.Empty);
    }

    // 껐다 켠 판도 저장된 기록으로 같은 소식이 실린다.
    [Test]
    public void StolenKinds_RestoredRun_HasOnlyLiftedKindsWithoutMoon()
    {
        RunNews news = CreateNews(new[] { LootKind.Hive, LootKind.Moon, LootKind.Sugar }, new Henchman[0]);

        Assert.That(news.StolenKinds, Is.EqualTo(new[] { LootKind.Sugar, LootKind.Hive }));
    }

    [Test]
    public void AntCount_RestoredRun_EqualsArmy()
    {
        HeistGame game = Restore(new[] { LootKind.Moon }, new Henchman[0]);

        Assert.That(new RunNews(game).AntCount, Is.EqualTo(game.Ants.Count));
    }

    [Test]
    public void Accomplices_NoneHired_IsEmpty()
    {
        RunNews news = CreateNews(new[] { LootKind.Moon }, new Henchman[0]);

        Assert.That(news.Accomplices, Is.Empty);
        Assert.That(news.IsWholeGang, Is.False);
    }

    [Test]
    public void IsWholeGang_ThreeHired_IsFalse()
    {
        RunNews news = CreateNews(
            new[] { LootKind.Moon }, new[] { Henchman.Stag, Henchman.Fly, Henchman.Roach });

        Assert.That(news.Accomplices, Is.EqualTo(new[] { Henchman.Stag, Henchman.Fly, Henchman.Roach }));
        Assert.That(news.IsWholeGang, Is.False);
    }

    [Test]
    public void IsWholeGang_FourHired_IsTrue()
    {
        RunNews news = CreateNews(
            new[] { LootKind.Moon }, new[] { Henchman.Fly, Henchman.Mantis, Henchman.Roach, Henchman.Stag });

        Assert.That(news.IsWholeGang, Is.True);
    }

    private RunNews CreateNews(IReadOnlyList<LootKind> lifted, IReadOnlyList<Henchman> hired)
    {
        return new RunNews(Restore(lifted, hired));
    }

    private HeistGame Restore(IReadOnlyList<LootKind> lifted, IReadOnlyList<Henchman> hired)
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = _prices.Stages.Count - 1;
        snapshot.IsFinished = true;
        snapshot.LiftedKinds = lifted;
        snapshot.Henchmen = hired;

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }
}
