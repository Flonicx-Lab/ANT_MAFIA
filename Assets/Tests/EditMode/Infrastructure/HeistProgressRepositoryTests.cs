using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

// 새 엔진의 판을 저장 문자열로 만들었다 되살려도 이어지는지 확인한다.
public class HeistProgressRepositoryTests
{
    private const int ConfigVersion = 3;
    private const double MidRunSeconds = 300; // 통째로 드는 몫이 커져, 더 늦으면 나르는 짐이 없는 순간이 온다

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
    }

    private HeistGame PlayMidRun()
    {
        HeistGame game = new(_prices, new Random(1));
        HeistAutoPlayer player = new(_prices, game, HeistPlayStyle.Bottleneck);
        player.Play(MidRunSeconds);

        // 저장하는 순간에 짐을 문 개미가 있어야 짐의 값이 지켜지는지 볼 수 있다.
        for (int i = 0; i < 100 && game.Ants.All(ant => ant.CargoAmount == 0m); i++)
        {
            player.Play(0.1);
        }

        return game;
    }

    private static string Save(HeistGame game)
    {
        return HeistProgressRepository.CreateProgressJson(game.CreateSnapshot(), ConfigVersion);
    }

    private static string WrapRow(string progress) => $"[{{\"progress\":{progress}}}]";

    private HeistGame Reopen(HeistGame game)
    {
        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(Save(game)));

        return HeistGame.Restore(_prices, new Random(2), snapshot);
    }

    // 진짜 장물이 드러나 누르기를 기다리는 판이다.
    private HeistGame OpenTreasure()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.PlacedCounts = new Dictionary<LootKind, int> { { LootKind.Sugar, 3 } };
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 6, IsTreasure = true }
        };
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        game.Advance(0.1);

        return game;
    }

    [Test]
    public void ReopenedRunKeepsSavedState()
    {
        HeistGame game = PlayMidRun();
        decimal cargo = game.Ants.Sum(ant => ant.LoadAmount)
            + game.Cards.Skills.FlyingAmount;

        HeistGame reopened = Reopen(game);

        Assert.That(game.StageIndex, Is.GreaterThan(0));
        Assert.That(cargo, Is.GreaterThan(0m));
        Assert.That(JToken.DeepEquals(JObject.Parse(Save(reopened)), JObject.Parse(Save(game))), Is.True); // 0.00과 0.0은 같은 값이다
        Assert.That(reopened.Balance.Amount, Is.EqualTo(game.Balance.Amount));
        Assert.That(reopened.GroundMoney.Amount, Is.EqualTo(game.GroundMoney.Amount + cargo));
        Assert.That(reopened.Ants.Sum(ant => ant.LoadAmount), Is.Zero);
        Assert.That(reopened.Buy(HeistPurchase.Jaw), Is.EqualTo(game.Buy(HeistPurchase.Jaw)));
        Assert.That(reopened.Balance.Amount, Is.EqualTo(game.Balance.Amount));
    }

    [Test]
    public void ReopenedRunKeepsOpenedSideLootsAndOldSaveHasNone()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Balance = new Money(100m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        Assert.That(game.OpenSideLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.None));

        HeistGame reopened = Reopen(game);
        Assert.That(reopened.IsLootOpen(LootKind.Cheese), Is.True);
        Assert.That(reopened.IsAlreadyPlaced(LootKind.Cheese), Is.True);

        JObject old = JObject.Parse(Save(new HeistGame(_prices, new Random(1))));
        ((JObject)old["heist"]).Remove("openedSideLoots");
        (HeistSnapshot oldSnapshot, _) = HeistProgressRepository.Parse(WrapRow(old.ToString()));
        Assert.That(oldSnapshot.OpenedSideLoots, Is.Empty);
    }

    [Test]
    public void ReopenedSafeKeepsTributeAndInterest()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.SafeTribute = new Money(31m);
        snapshot.SafeInterest = new Money(3.1m);

        HeistGame reopened = Reopen(HeistGame.Restore(_prices, new Random(1), snapshot));

        Assert.That(reopened.Safe.Tribute.Amount, Is.EqualTo(31m));
        Assert.That(reopened.Safe.Interest.Amount, Is.EqualTo(3.1m));
    }

    [Test]
    public void SaveWithoutSafeOpensWithEmptySafe()
    {
        JObject progress = JObject.Parse(Save(PlayMidRun()));
        ((JObject)progress["heist"]).Remove("safe");

        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(progress.ToString()));

        Assert.That(snapshot.SafeTribute.Amount + snapshot.SafeInterest.Amount, Is.Zero);
    }

    [Test]
    public void CapoSurvivesReopenAndIsMissingInOldRecord()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], 7).ToArray();
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        game.MergeCapo();

        Assert.That(Reopen(game).Capos.Count, Is.EqualTo(1));

        JObject old = JObject.Parse(Save(game));

        foreach (JToken ant in old["heist"]["ants"])
        {
            ((JObject)ant).Remove("isCapo");
        }

        (HeistSnapshot reopened, _) = HeistProgressRepository.Parse(WrapRow(old.ToString()));
        Assert.That(reopened.Ants.Any(ant => ant.IsCapo), Is.False);
    }

    // 큰 손바닥을 가진 채 저장한 판은 뭉칫돈을 가진 판으로 열린다.
    [Test]
    public void SavedBigPalmOpensAsBundle()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Cards.Cards = new[] { CardKind.Broom, CardKind.Bundle };
        string saved = HeistProgressRepository.CreateProgressJson(snapshot, ConfigVersion);

        Assert.That(saved, Does.Contain("BigPalm"));

        (HeistSnapshot reopened, _) = HeistProgressRepository.Parse(WrapRow(saved));
        Assert.That(reopened.Cards.Cards, Is.EqualTo(new[] { CardKind.Broom, CardKind.Bundle }));
    }

    [Test]
    public void ReopenedAntsStartSpreadOnWayToLoot()
    {
        HeistGame reopened = Reopen(PlayMidRun());

        Assert.That(reopened.Ants.All(ant => ant.State == AntState.Returning), Is.True);
        // 걸음이 다른 유형끼리는 남은 시간이 우연히 같을 수 있어 유형과 함께 센다.
        Assert.That(reopened.Ants.Select(ant => (ant.Kind, ant.RemainingSeconds)).Distinct().Count(),
            Is.EqualTo(reopened.Ants.Count));
    }

    [Test]
    public void LiftedLootIsPutDownWithoutMoney()
    {
        HeistGame game = OpenTreasure();
        Loot sugar = game.Loots[0];

        Assert.That(game.Steal(sugar), Is.EqualTo(HeistFailure.None));
        Assert.That(sugar.IsBeingLifted, Is.True);

        HeistGame reopened = Reopen(game);

        Assert.That(reopened.Loots.Single().IsBeingLifted, Is.False);
        Assert.That(reopened.Loots.Single().RemainingPieces, Is.EqualTo(sugar.RemainingPieces));
        Assert.That(reopened.Balance.Amount, Is.EqualTo(game.Balance.Amount));
        Assert.That(reopened.GroundMoney.Amount, Is.EqualTo(game.CreateSnapshot().GroundMoney.Amount));
    }

    [Test]
    public void TreasureSurvivesReopenAndIsMissingInOldRecord()
    {
        HeistGame game = OpenTreasure();
        game.Steal(game.Loots[0]);
        JObject progress = JObject.Parse(Save(game));
        progress.SelectToken("heist.placedLoots").Parent.Remove();
        progress.SelectToken("heist.loots[0].isMarked").Parent.Remove();
        progress.SelectToken("heist.loots[0].isTreasure").Parent.Remove();
        string oldRecord = progress.ToString();

        (HeistSnapshot oldSnapshot, _) = HeistProgressRepository.Parse(WrapRow(oldRecord));

        Assert.That(Reopen(game).Loots.Single().IsMarked, Is.True);
        Assert.That(Reopen(game).Loots.Single().IsTreasure, Is.True);
        Assert.That(Reopen(game).CreateSnapshot().PlacedCounts[LootKind.Sugar], Is.EqualTo(3));
        Assert.That(oldSnapshot.Loots.Single().IsMarked, Is.False);
        Assert.That(oldSnapshot.Loots.Single().IsTreasure, Is.False);
        Assert.That(oldSnapshot.PlacedCounts, Is.Empty);
    }

    // 외상, 훔친 횟수, 황금은 저장되고, 그것이 없던 때의 기록은 없는 것으로 읽는다.
    [Test]
    public void MarketGoodsSurviveReopenAndAreMissingInOldRecord()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.Debt = new Money(12m);
        snapshot.TheftsByLoot = new Dictionary<LootKind, int> { { LootKind.Donut, 2 } };
        snapshot.Loots.Single().IsGolden = true;
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        JObject oldRecord = JObject.Parse(Save(game));
        oldRecord.SelectToken("heist.debt").Parent.Remove();
        oldRecord.SelectToken("heist.market.thefts").Parent.Remove();
        oldRecord.SelectToken("heist.loots[0].isGolden").Parent.Remove();

        HeistSnapshot reopened = Reopen(game).CreateSnapshot();
        (HeistSnapshot old, _) = HeistProgressRepository.Parse(WrapRow(oldRecord.ToString()));

        Assert.That(reopened.Debt.Amount, Is.EqualTo(12m));
        Assert.That(reopened.TheftsByLoot[LootKind.Donut], Is.EqualTo(2));
        Assert.That(reopened.Loots.Single().IsGolden, Is.True);
        Assert.That(old.Debt.Amount, Is.Zero);
        Assert.That(old.TheftsByLoot, Is.Empty);
        Assert.That(old.Loots.Single().IsGolden, Is.False);
    }

    [Test]
    public void OwedLootSurvivesReopenAndIsMissingInOldRecord()
    {
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 1;
        snapshot.UnlockedLoot = LootKind.Donut;
        snapshot.OwedLoot = LootKind.Donut;
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);
        JObject oldRecord = JObject.Parse(Save(game));
        oldRecord.SelectToken("heist.owedLoot").Parent.Remove();

        (HeistSnapshot old, _) = HeistProgressRepository.Parse(WrapRow(oldRecord.ToString()));

        Assert.That(Reopen(game).CreateSnapshot().OwedLoot, Is.EqualTo(LootKind.Donut));
        Assert.That(old.OwedLoot, Is.Null);
    }

    [Test]
    public void ReopenedRunCanBeFinished()
    {
        HeistGame reopened = Reopen(PlayMidRun());

        double? seconds = new HeistAutoPlayer(_prices, reopened, HeistPlayStyle.Bottleneck).Play(1800);

        Assert.That(seconds, Is.Not.Null);
        Assert.That(Reopen(reopened).IsFinished, Is.True);
    }

    [Test]
    public void SavedEarthOpensAsMoon()
    {
        JObject progress = JObject.Parse(Save(new HeistGame(_prices, new Random(1))));
        progress["stageIndex"] = 4;
        progress["heist"]["unlockedLoot"] = "Earth";
        progress["heist"]["loots"] = JArray.Parse("[{\"kind\":\"Earth\",\"pieces\":100}]");

        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(progress.ToString()));
        HeistGame reopened = HeistGame.Restore(_prices, new Random(2), snapshot);
        JObject saved = JObject.Parse(Save(reopened));

        Assert.That((int)LootKind.Moon, Is.EqualTo(4));
        Assert.That(reopened.UnlockedLoot, Is.EqualTo(LootKind.Moon));
        Assert.That(reopened.Loots.Single().Kind, Is.EqualTo(LootKind.Moon));
        Assert.That((int)saved["stageIndex"], Is.EqualTo(4));
        Assert.That((string)saved["heist"]["unlockedLoot"], Is.EqualTo("Earth"));
        Assert.That((string)saved["heist"]["loots"][0]["kind"], Is.EqualTo("Earth"));
    }

    [Test]
    public void CountOverPriceMaximumIsKept()
    {
        JObject progress = JObject.Parse(Save(new HeistGame(_prices, new Random(1))));
        progress["heist"]["purchases"]["Errand"] = 2;

        (HeistSnapshot snapshot, int version) = HeistProgressRepository.Parse(WrapRow(progress.ToString()));
        HeistGame reopened = HeistGame.Restore(_prices, new Random(2), snapshot);

        Assert.That(version, Is.EqualTo(ConfigVersion));
        Assert.That(reopened.Levels.GetCount(HeistPurchase.Errand), Is.EqualTo(2));
    }

    [TestCase("[]")]
    [TestCase("[{\"progress\":{\"balance\":10,\"stageIndex\":1,\"squads\":[]}}]")]
    public void MissingOrOldRecordReadsAsNone(string json)
    {
        Assert.That(HeistProgressRepository.Parse(json).Snapshot, Is.Null);
    }

    [TestCase("heist", "null")]
    [TestCase("heist.balance", null)]
    [TestCase("heist.balance", "-1")]
    [TestCase("heist.groundMoney", "-1")]
    [TestCase("heist.debt", "-1")]
    [TestCase("heist.unlockedLoot", "\"Moon\"")]
    [TestCase("heist.unlockedLoot", "\"Donut\"")]
    [TestCase("heist.errandLoot", null)]
    [TestCase("heist.purchases", "{\"Jaw\":-1}")]
    [TestCase("heist.purchases", "{\"3\":1}")]
    [TestCase("heist.placedLoots", "{\"Sugar\":-1}")]
    [TestCase("heist.ants", "[]")]
    [TestCase("heist.loots", "[{\"kind\":\"Sugar\",\"pieces\":0}]")]
    [TestCase("heist.market.ruleOffer", null)]
    [TestCase("stageIndex", "5")]
    [TestCase("stageIndex", null)]
    [TestCase("configVersion", null)]
    public void BrokenRecordIsRejected(string path, string replacement)
    {
        JObject progress = JObject.Parse(Save(new HeistGame(_prices, new Random(1))));
        JToken token = progress.SelectToken(path);

        if (replacement == null)
        {
            token.Parent.Remove();
        }
        else
        {
            token.Replace(JToken.Parse(replacement));
        }

        Assert.Throws<InvalidDataException>(() => HeistProgressRepository.Parse(WrapRow(progress.ToString())));
    }
}
