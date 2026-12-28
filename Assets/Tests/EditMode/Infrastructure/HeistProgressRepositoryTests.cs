using System;
using System.Collections.Generic;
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

    private HeistManager PlayMidRun()
    {
        HeistManager heist = new(_prices, new Random(1));
        HeistAutoPlayer player = new(_prices, heist, HeistPlayStyle.Bottleneck);
        player.Play(MidRunSeconds);

        // 저장하는 순간에 짐을 문 개미가 있어야 짐의 값이 지켜지는지 볼 수 있다.
        for (int i = 0; i < 100 && heist.Ant.Ants.All(ant => ant.CargoAmount == 0m); i++)
        {
            player.Play(0.1);
        }

        return heist;
    }

    private static string Save(HeistManager heist)
    {
        return HeistProgressRepository.CreateProgressJson(heist.CreateSnapshot(), ConfigVersion);
    }

    private static string WrapRow(string progress) => $"[{{\"progress\":{progress}}}]";

    private HeistManager Reopen(HeistManager heist)
    {
        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(Save(heist)));

        return HeistManager.Restore(_prices, new Random(2), snapshot);
    }

    // 진짜 장물이 드러나 누르기를 기다리는 판이다.
    private HeistManager OpenTreasure()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.PlacedCounts = new Dictionary<LootKind, int> { { LootKind.Sugar, 3 } };
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 6, IsTreasure = true }
        };
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        heist.Advance(0.1);

        return heist;
    }

    [Test]
    public void ReopenedRunKeepsSavedState()
    {
        HeistManager heist = PlayMidRun();
        decimal cargo = heist.Ant.Ants.Sum(ant => ant.LoadAmount)
            + heist.Card.Skills.FlyingAmount;

        HeistManager reopened = Reopen(heist);

        Assert.That(heist.Zone.StageIndex, Is.GreaterThan(0));
        Assert.That(cargo, Is.GreaterThan(0m));
        Assert.That(JToken.DeepEquals(JObject.Parse(Save(reopened)), JObject.Parse(Save(heist))), Is.True); // 0.00과 0.0은 같은 값이다
        Assert.That(reopened.Money.Balance.Amount, Is.EqualTo(heist.Money.Balance.Amount));
        Assert.That(reopened.Money.GroundMoney.Amount, Is.EqualTo(heist.Money.GroundMoney.Amount + cargo));
        Assert.That(reopened.Ant.Ants.Sum(ant => ant.LoadAmount), Is.Zero);
        Assert.That(reopened.Shop.Buy(HeistPurchase.Jaw), Is.EqualTo(heist.Shop.Buy(HeistPurchase.Jaw)));
        Assert.That(reopened.Money.Balance.Amount, Is.EqualTo(heist.Money.Balance.Amount));
    }

    [Test]
    public void ReopenedRunKeepsOpenedSideLootsAndOldSaveHasNone()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Balance = new Money(100m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        Assert.That(heist.Loot.OpenSideLoot(LootKind.Cheese), Is.EqualTo(HeistFailure.None));

        HeistManager reopened = Reopen(heist);
        Assert.That(reopened.Loot.IsLootOpen(LootKind.Cheese), Is.True);
        Assert.That(reopened.Loot.IsAlreadyPlaced(LootKind.Cheese), Is.True);

        JObject old = JObject.Parse(Save(new HeistManager(_prices, new Random(1))));
        ((JObject)old["heist"]).Remove("openedSideLoots");
        (HeistSnapshot oldSnapshot, _) = HeistProgressRepository.Parse(WrapRow(old.ToString()));
        Assert.That(oldSnapshot.OpenedSideLoots, Is.Empty);
    }

    [Test]
    public void ReopenedSafeKeepsTributeAndInterest()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.SafeTribute = new Money(31m);
        snapshot.SafeInterest = new Money(3.1m);

        HeistManager reopened = Reopen(HeistManager.Restore(_prices, new Random(1), snapshot));

        Assert.That(reopened.Money.Safe.Tribute.Amount, Is.EqualTo(31m));
        Assert.That(reopened.Money.Safe.Interest.Amount, Is.EqualTo(3.1m));
    }

    [Test]
    public void SaveWithoutSafeOpensWithEmptySafe()
    {
        JObject progress = JObject.Parse(Save(PlayMidRun()));
        ((JObject)progress["heist"]).Remove("safe");

        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(progress.ToString()));

        Assert.That(snapshot.SafeTribute.Amount + snapshot.SafeInterest.Amount, Is.Zero);
    }

    private HeistManager CreateGameWithSquads(int workerCount, int squadCount)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(snapshot.Ants[0], workerCount).ToArray();
        snapshot.Balance = new Money(1000000m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        for (int i = 0; i < squadCount; i++)
        {
            heist.Shop.PromoteCapo();
        }

        return heist;
    }

    private static string DescribeSquads(HeistManager heist)
    {
        return string.Join(" ", heist.Ant.Ants.Select(ant => $"{ant.Squad?.Number ?? 0}{(ant.IsCapo ? "간부" : "")}"));
    }

    [Test]
    public void SquadsSurviveReopen()
    {
        HeistManager heist = CreateGameWithSquads(20, 3);
        HeistManager reopened = Reopen(heist);

        Assert.That(reopened.Shop.Capos.Count, Is.EqualTo(3));
        Assert.That(DescribeSquads(reopened), Is.EqualTo(DescribeSquads(heist)));
        Assert.That(DescribeSquads(Reopen(reopened)), Is.EqualTo(DescribeSquads(heist)));
    }

    [Test]
    public void RecordBeforeCaposOpensWithoutSquads()
    {
        JObject old = JObject.Parse(Save(CreateGameWithSquads(7, 1)));

        foreach (JToken ant in old["heist"]["ants"])
        {
            ((JObject)ant).Remove("isCapo");
            ((JObject)ant).Remove("squad");
        }

        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(old.ToString()));

        Assert.That(HeistManager.Restore(_prices, new Random(1), snapshot).Shop.Capos.Count, Is.Zero);
    }

    // 조가 생기기 전에 합친 간부 둘이 남은 일개미 여섯을 넷과 둘로 나눠 받는다.
    [Test]
    public void RecordBeforeSquadsGivesWorkersToCapos()
    {
        JObject old = JObject.Parse(Save(CreateGameWithSquads(8, 0)));
        var ants = (JArray)old["heist"]["ants"];

        foreach (JToken ant in ants)
        {
            ((JObject)ant).Remove("squad");
        }

        ants[0]["isCapo"] = true;
        ants[5]["isCapo"] = true;
        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(old.ToString()));
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        Assert.That(heist.Ant.Ants.Count, Is.EqualTo(8));
        Assert.That(DescribeSquads(heist), Is.EqualTo("1간부 1 1 1 1 2간부 2 2"));
        Assert.That(DescribeSquads(Reopen(heist)), Is.EqualTo(DescribeSquads(heist)));
    }

    // 빗자루, 큰 손바닥, 돈 회오리를 가진 채 저장한 판은 그 자리를 이은 카드를 가진 판으로 열린다.
    [Test]
    public void ReplacedCardsOpenAsTheirSuccessors()
    {
        CardKind[] successors = { CardKind.Command, CardKind.Loyalty, CardKind.Discipline };
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Cards.Cards = successors;
        string saved = HeistProgressRepository.CreateProgressJson(snapshot, ConfigVersion);

        Assert.That(saved, Does.Contain("Broom").And.Contain("BigPalm").And.Contain("MoneyWhirl"));

        (HeistSnapshot reopened, _) = HeistProgressRepository.Parse(WrapRow(saved));
        Assert.That(reopened.Cards.Cards, Is.EqualTo(successors));
    }

    [Test]
    public void ReopenedAntsStartSpreadOnWayToLoot()
    {
        HeistManager reopened = Reopen(PlayMidRun());

        Assert.That(reopened.Ant.Ants.All(ant => ant.State == AntState.Returning), Is.True);
        // 걸음이 다른 유형끼리는 남은 시간이 우연히 같을 수 있어 유형과 함께 센다.
        Assert.That(reopened.Ant.Ants.Select(ant => (ant.Kind, ant.RemainingSeconds)).Distinct().Count(),
            Is.EqualTo(reopened.Ant.Ants.Count));
    }

    [Test]
    public void LiftedLootIsPutDownWithoutMoney()
    {
        HeistManager heist = OpenTreasure();
        Loot sugar = heist.Loot.Loots[0];

        Assert.That(heist.Lift.Steal(sugar), Is.EqualTo(HeistFailure.None));
        Assert.That(sugar.IsBeingLifted, Is.True);

        HeistManager reopened = Reopen(heist);

        Assert.That(reopened.Loot.Loots.Single().IsBeingLifted, Is.False);
        Assert.That(reopened.Loot.Loots.Single().RemainingPieces, Is.EqualTo(sugar.RemainingPieces));
        Assert.That(reopened.Money.Balance.Amount, Is.EqualTo(heist.Money.Balance.Amount));
        Assert.That(reopened.Money.GroundMoney.Amount, Is.EqualTo(heist.CreateSnapshot().GroundMoney.Amount));
    }

    [Test]
    public void TreasureSurvivesReopenAndIsMissingInOldRecord()
    {
        HeistManager heist = OpenTreasure();
        heist.Lift.Steal(heist.Loot.Loots[0]);
        JObject progress = JObject.Parse(Save(heist));
        progress.SelectToken("heist.placedLoots").Parent.Remove();
        progress.SelectToken("heist.loots[0].isMarked").Parent.Remove();
        progress.SelectToken("heist.loots[0].isTreasure").Parent.Remove();
        string oldRecord = progress.ToString();

        (HeistSnapshot oldSnapshot, _) = HeistProgressRepository.Parse(WrapRow(oldRecord));

        Assert.That(Reopen(heist).Loot.Loots.Single().IsMarked, Is.True);
        Assert.That(Reopen(heist).Loot.Loots.Single().IsTreasure, Is.True);
        Assert.That(Reopen(heist).CreateSnapshot().PlacedCounts[LootKind.Sugar], Is.EqualTo(3));
        Assert.That(oldSnapshot.Loots.Single().IsMarked, Is.False);
        Assert.That(oldSnapshot.Loots.Single().IsTreasure, Is.False);
        Assert.That(oldSnapshot.PlacedCounts, Is.Empty);
    }

    // 외상, 훔친 횟수, 황금은 저장되고, 그것이 없던 때의 기록은 없는 것으로 읽는다.
    [Test]
    public void MarketGoodsSurviveReopenAndAreMissingInOldRecord()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Debt = new Money(12m);
        snapshot.TheftsByLoot = new Dictionary<LootKind, int> { { LootKind.Donut, 2 } };
        snapshot.Loots.Single().IsGolden = true;
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        JObject oldRecord = JObject.Parse(Save(heist));
        oldRecord.SelectToken("heist.debt").Parent.Remove();
        oldRecord.SelectToken("heist.market.thefts").Parent.Remove();
        oldRecord.SelectToken("heist.loots[0].isGolden").Parent.Remove();

        HeistSnapshot reopened = Reopen(heist).CreateSnapshot();
        (HeistSnapshot old, _) = HeistProgressRepository.Parse(WrapRow(oldRecord.ToString()));

        Assert.That(reopened.Debt.Amount, Is.EqualTo(12m));
        Assert.That(reopened.TheftsByLoot[LootKind.Donut], Is.EqualTo(2));
        Assert.That(reopened.Loots.Single().IsGolden, Is.True);
        Assert.That(old.Debt.Amount, Is.Zero);
        Assert.That(old.TheftsByLoot, Is.Empty);
        Assert.That(old.Loots.Single().IsGolden, Is.False);
    }

    [Test]
    public void HenchmenSurviveReopenAndAreMissingInOldRecord()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Henchmen = new[] { Henchman.Roach, Henchman.Stag };
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        JObject oldRecord = JObject.Parse(Save(heist));
        oldRecord.SelectToken("heist.henchmen").Parent.Remove();

        (HeistSnapshot old, _) = HeistProgressRepository.Parse(WrapRow(oldRecord.ToString()));

        Assert.That(Reopen(heist).Shop.Henchmen.Hired, Is.EqualTo(new[] { Henchman.Roach, Henchman.Stag }));
        Assert.That(old.Henchmen, Is.Empty);
    }

    [Test]
    public void OwedLootSurvivesReopenAndIsMissingInOldRecord()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 1;
        snapshot.UnlockedLoot = LootKind.Donut;
        snapshot.OwedLoot = LootKind.Donut;
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        JObject oldRecord = JObject.Parse(Save(heist));
        oldRecord.SelectToken("heist.owedLoot").Parent.Remove();

        (HeistSnapshot old, _) = HeistProgressRepository.Parse(WrapRow(oldRecord.ToString()));

        Assert.That(Reopen(heist).CreateSnapshot().OwedLoot, Is.EqualTo(LootKind.Donut));
        Assert.That(old.OwedLoot, Is.Null);
    }

    [Test]
    public void ReopenedRunCanBeFinished()
    {
        HeistManager reopened = Reopen(PlayMidRun());

        double? seconds = new HeistAutoPlayer(_prices, reopened, HeistPlayStyle.Bottleneck).Play(1800);

        Assert.That(seconds, Is.Not.Null);
        Assert.That(Reopen(reopened).IsFinished, Is.True);
    }

    [Test]
    public void SavedEarthOpensAsMoon()
    {
        JObject progress = JObject.Parse(Save(new HeistManager(_prices, new Random(1))));
        progress["stageIndex"] = 4;
        progress["heist"]["unlockedLoot"] = "Earth";
        progress["heist"]["loots"] = JArray.Parse("[{\"kind\":\"Earth\",\"pieces\":100}]");

        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(progress.ToString()));
        HeistManager reopened = HeistManager.Restore(_prices, new Random(2), snapshot);
        JObject saved = JObject.Parse(Save(reopened));

        Assert.That((int)LootKind.Moon, Is.EqualTo(4));
        Assert.That(reopened.Loot.UnlockedLoot, Is.EqualTo(LootKind.Moon));
        Assert.That(reopened.Loot.Loots.Single().Kind, Is.EqualTo(LootKind.Moon));
        Assert.That((int)saved["stageIndex"], Is.EqualTo(4));
        Assert.That((string)saved["heist"]["unlockedLoot"], Is.EqualTo("Earth"));
        Assert.That((string)saved["heist"]["loots"][0]["kind"], Is.EqualTo("Earth"));
    }

    [Test]
    public void CountOverPriceMaximumIsKept()
    {
        JObject progress = JObject.Parse(Save(new HeistManager(_prices, new Random(1))));
        progress["heist"]["purchases"]["Errand"] = 2;

        (HeistSnapshot snapshot, int version) = HeistProgressRepository.Parse(WrapRow(progress.ToString()));
        HeistManager reopened = HeistManager.Restore(_prices, new Random(2), snapshot);

        Assert.That(version, Is.EqualTo(ConfigVersion));
        Assert.That(reopened.Shop.Levels.GetCount(HeistPurchase.Errand), Is.EqualTo(2));
    }

    // 업그레이드를 다시 짜기 전 가격표 14번으로 저장한 판이다. 훈련이 없고 굴은 한 번만 넓혔다.
    [TestCase(3, "Car", 1200)]
    [TestCase(4, "Earth", 20000)]
    public void SaveBeforeTrainingsOpensUnchangedAndCanBeFinished(int stage, string loot, int pieces)
    {
        const string Ant = @"{""kind"":""Worker"",""evolution"":""Sticky"",""isCapo"":false,""carries"":[5,7,0,0]}";
        string saved = $@"{{""stageIndex"":{stage},""configVersion"":14,""heist"":{{""balance"":306.32,""groundMoney"":12.5,
            ""debt"":0,""safe"":{{""tribute"":0,""interest"":0}},""unlockedLoot"":""{loot}"",""openedSideLoots"":[],
            ""errandLoot"":null,""owedLoot"":null,""isFinished"":false,""liftedLoots"":[""Sugar"",""Donut"",""Watermelon""],
            ""placedLoots"":{{""Sugar"":4,""Donut"":3,""Watermelon"":2,""Car"":1}},
            ""purchases"":{{""Worker"":17,""Jaw"":2,""Crit"":2,""HoneyPot"":2,""HoleWidth"":1,""Collector"":2,""Mouth"":1}},
            ""ants"":[{string.Join(",", Enumerable.Repeat(Ant, 19))}],
            ""loots"":[{{""kind"":""{loot}"",""pieces"":{pieces},""isMarked"":false,""isGolden"":false,""isTreasure"":false}}],
            ""market"":{{""counts"":{{""LeatherBag"":1,""SteelTeeth"":1,""Bargain"":1}},""thefts"":{{}},""ruleOffer"":""Bargain""}},
            ""cards"":{{""barPieces"":1292,""pickCount"":5,""owned"":[""Charge"",""Domino"",""Might""],""synergies"":[],
            ""offer"":[],""isRerollUsed"":false}}}}}}";

        (HeistSnapshot snapshot, _) = HeistProgressRepository.Parse(WrapRow(saved));
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        Assert.That(heist.Zone.StageIndex, Is.EqualTo(stage));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(306.32m));
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(12.5m));
        Assert.That(heist.Ant.Ants.Count, Is.EqualTo(19));
        Assert.That(heist.Loot.Loots.Single().RemainingPieces, Is.EqualTo(pieces));
        Assert.That(heist.Shop.Levels.GetCount(HeistPurchase.HoneyPot), Is.EqualTo(2));
        Assert.That(heist.Shop.Market.GetCount(ShopItem.SteelTeeth), Is.EqualTo(1));
        Assert.That(new HeistAutoPlayer(_prices, heist, HeistPlayStyle.Bottleneck).Play(1800), Is.Not.Null);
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
        JObject progress = JObject.Parse(Save(new HeistManager(_prices, new Random(1))));
        JToken token = progress.SelectToken(path);

        if (replacement == null)
        {
            token.Parent.Remove();
        }
        else
        {
            token.Replace(JToken.Parse(replacement));
        }

        Assert.Throws<BrokenDataException>(() => HeistProgressRepository.Parse(WrapRow(progress.ToString())));
    }
}
