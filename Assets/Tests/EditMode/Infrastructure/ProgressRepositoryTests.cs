using System.IO;
using NUnit.Framework;

// 서버에 남은 진행 상태를 온전할 때만 받아들이는지 확인한다.
public class ProgressRepositoryTests
{
    private const string ValidJson = @"[{""progress"":{""balance"":9.5,""revenue"":20,""hireCount"":3,
        ""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""},{""id"":3,""kind"":""Carrier"",""grade"":""Rare""}]}}]";

    [Test]
    public void Parse_ValidJson_KeepsSavedValues()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.AreEqual(9.5m, snapshot.Balance.Amount);
        Assert.AreEqual(20m, snapshot.Revenue.Amount);
        Assert.AreEqual(3, snapshot.HireCount);
        Assert.AreEqual(2, snapshot.Squads.Count);
        Assert.AreEqual(AntGrade.Rare, snapshot.Squads[1].Grade);
    }

    [Test]
    public void Parse_NoStageIndex_ReadsAsFirstStage()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.AreEqual(0, snapshot.StageIndex);
    }

    [Test]
    public void Parse_StageIndex_KeepsSavedStage()
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3,""stageIndex"":2,");

        ProgressSnapshot snapshot = ProgressRepository.Parse(json);

        Assert.AreEqual(2, snapshot.StageIndex);
    }

    [TestCase(@"""stageIndex"":-1,")]
    [TestCase(@"""stageIndex"":""abc"",")]
    public void Parse_UnusableStageIndex_Throws(string stageField)
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3," + stageField);

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [Test]
    public void CreateProgressJson_WithStage_RoundTripsThroughParse()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var saved = new ProgressSnapshot(new Money(7.5m), new Money(30m), 2, squads, 3);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.AreEqual(3, loaded.StageIndex);
        Assert.AreEqual(7.5m, loaded.Balance.Amount);
        Assert.AreEqual(30m, loaded.Revenue.Amount);
        Assert.AreEqual(2, loaded.HireCount);
    }

    [Test]
    public void Parse_NoCards_ReadsAsNoCards()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.AreEqual(0, snapshot.Cards.Count);
    }

    [Test]
    public void CreateProgressJson_WithCards_RoundTripsThroughParse()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var cards = new[]
        {
            new Card(CardAbility.BulkContract, AntGrade.Rare),
            new Card(CardAbility.GoldenLoad, AntGrade.Legendary),
        };
        var saved = new ProgressSnapshot(new Money(7.5m), new Money(30m), 2, squads, 3, cards);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.AreEqual(2, loaded.Cards.Count);
        Assert.AreEqual(CardAbility.BulkContract, loaded.Cards[0].Ability);
        Assert.AreEqual(AntGrade.Rare, loaded.Cards[0].Grade);
        Assert.AreEqual(CardAbility.GoldenLoad, loaded.Cards[1].Ability);
        Assert.AreEqual(AntGrade.Legendary, loaded.Cards[1].Grade);
    }

    [TestCase(@"[{""ability"":""Ghost"",""grade"":""Common""}]")]
    [TestCase(@"[{""ability"":""None"",""grade"":""Common""}]")]
    [TestCase(@"[{""ability"":""Might"",""grade"":""99""}]")]
    [TestCase(@"[{""ability"":""Might""}]")]
    [TestCase(@"[{""ability"":""Might"",""grade"":""Common""},{""ability"":""Might"",""grade"":""Rare""}]")]
    public void Parse_UnusableCards_Throws(string cardsJson)
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3,""cards"":" + cardsJson + ",");

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [Test]
    public void Parse_NoSegments_ReadsAsNotStarted()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.IsFalse(snapshot.Segments.IsStarted);
    }

    [Test]
    public void CreateProgressJson_WithSegments_RoundTripsThroughParse()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var segments = new SegmentReward(20.5m, 1, 2);
        var saved = new ProgressSnapshot(new Money(7.5m), new Money(30m), 2, squads, 3, segments: segments);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.IsTrue(loaded.Segments.IsStarted);
        Assert.AreEqual(20.5m, loaded.Segments.StartStrength);
        Assert.AreEqual(1, loaded.Segments.ProfitCount);
        Assert.AreEqual(2, loaded.Segments.BreakthroughCount);
    }

    [Test]
    public void CreateProgressJson_WithOperations_RoundTripsThroughParse()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var segments = new SegmentReward(39m, 3, 0);
        segments.Operate(4, EarthOperation.SpecialContract);
        segments.Operate(4, EarthOperation.TotalMobilization);
        var saved = new ProgressSnapshot(new Money(7.5m), new Money(30m), 2, squads, 4, segments: segments);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.AreEqual(1, loaded.Segments.ContractCount);
        Assert.AreEqual(1, loaded.Segments.MobilizationCount);
    }

    [Test]
    public void Parse_NoOperations_ReadsAsNoneChosen()
    {
        string json = ValidJson.Replace(@"""hireCount"":3,",
            @"""hireCount"":3,""stageIndex"":4,""segments"":{""startStrength"":10,""profitCount"":1,""breakthroughCount"":0},");

        ProgressSnapshot snapshot = ProgressRepository.Parse(json);

        Assert.AreEqual(0, snapshot.Segments.ContractCount);
        Assert.AreEqual(0, snapshot.Segments.MobilizationCount);
    }

    [TestCase(4, @"""contractCount"":2,""mobilizationCount"":0")]
    [TestCase(4, @"""contractCount"":1,""mobilizationCount"":1")]
    [TestCase(4, @"""contractCount"":-1,""mobilizationCount"":0")]
    [TestCase(3, @"""contractCount"":1,""mobilizationCount"":0")]
    public void Parse_MoreOperationsThanOpened_Throws(int stageIndex, string operationsJson)
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3,""stageIndex"":" + stageIndex
            + @",""segments"":{""startStrength"":10,""profitCount"":1,""breakthroughCount"":0," + operationsJson + "},");

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [Test]
    public void Parse_NoPolicy_ReadsAsBalance()
    {
        Assert.AreEqual(HirePolicy.Balance, ProgressRepository.Parse(ValidJson).Segments.Policy);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CreateProgressJson_WithPolicy_RoundTripsThroughParse(bool isStarted)
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        SegmentReward segments = isStarted ? new SegmentReward(20.5m, 1, 0) : new SegmentReward();
        segments.SetPolicy(HirePolicy.Breakthrough);
        var saved = new ProgressSnapshot(new Money(7.5m), new Money(30m), 2, squads, 3, segments: segments);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.AreEqual(HirePolicy.Breakthrough, loaded.Segments.Policy);
        Assert.AreEqual(isStarted, loaded.Segments.IsStarted);
    }

    [TestCase(@"""Ghost""")]
    [TestCase(@"""1""")]
    public void Parse_UnusablePolicy_Throws(string policyJson)
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3,""policy"":" + policyJson + ",");

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [TestCase(@"{""startStrength"":-1,""profitCount"":0,""breakthroughCount"":0}")]
    [TestCase(@"{""startStrength"":10,""profitCount"":-1,""breakthroughCount"":0}")]
    [TestCase(@"{""startStrength"":10,""profitCount"":3,""breakthroughCount"":1}")]
    [TestCase("5")]
    [TestCase(@"{""startStrength"":10,""profitCount"":1}")]
    public void Parse_UnusableSegments_Throws(string segmentsJson)
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3,""stageIndex"":3,""segments"":" + segmentsJson + ",");

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [Test]
    public void Parse_NoCommandUpgrades_ReadsAsNothingBought()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.AreEqual(0, snapshot.CommandPowerLevel);
        Assert.AreEqual(1, snapshot.CommandRangeLevel);
    }

    [Test]
    public void CreateProgressJson_CommandUpgrades_RoundTrip()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var saved = new ProgressSnapshot(new Money(1m), new Money(1m), 1, squads, 1, null, 2, 3);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.AreEqual(2, loaded.CommandPowerLevel);
        Assert.AreEqual(3, loaded.CommandRangeLevel);
    }

    [Test]
    public void Parse_SegmentsOnStageWithoutSegments_Throws()
    {
        string json = ValidJson.Replace(@"""hireCount"":3,",
            @"""hireCount"":3,""segments"":{""startStrength"":1,""profitCount"":0,""breakthroughCount"":0},");

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [Test]
    public void Parse_NoResultCounts_ReadsAsZero()
    {
        ProgressSnapshot snapshot = ProgressRepository.Parse(ValidJson);

        Assert.AreEqual(0, snapshot.PeakSquadCount);
        Assert.AreEqual(0, snapshot.MaturityCount);
    }

    [Test]
    public void CreateProgressJson_ResultCounts_RoundTrip()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var saved = new ProgressSnapshot(
            new Money(0m), new Money(0m), 1, squads, peakSquadCount: 12, maturityCount: 4);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.AreEqual(12, loaded.PeakSquadCount);
        Assert.AreEqual(4, loaded.MaturityCount);
    }

    [Test]
    public void CreateProgressJson_Cleared_RoundTripsAndOldRecordIsNotCleared()
    {
        var squads = new[] { new Squad(1, AntKind.Carrier, AntGrade.Common) };
        var saved = new ProgressSnapshot(new Money(0m), new Money(0m), 1, squads, 4, isCleared: true);

        string progressJson = ProgressRepository.CreateProgressJson(saved);
        ProgressSnapshot loaded = ProgressRepository.Parse(@"[{""progress"":" + progressJson + "}]");

        Assert.IsTrue(loaded.IsCleared);
        Assert.IsFalse(ProgressRepository.Parse(ValidJson).IsCleared);
    }

    [TestCase(@"""peakSquadCount"":-1,")]
    [TestCase(@"""maturityCount"":-1,")]
    public void Parse_NegativeResultCount_Throws(string countField)
    {
        string json = ValidJson.Replace(@"""hireCount"":3,", @"""hireCount"":3," + countField);

        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }

    [Test]
    public void Parse_NoRow_ReturnsNull()
    {
        Assert.IsNull(ProgressRepository.Parse("[]"));
    }

    [TestCase(@"[{""progress"":{""balance"":-1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Ghost"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""99""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":3,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""},{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase(@"[{""progress"":{""balance"":1,""revenue"":20,""hireCount"":0,""squads"":[{""id"":1,""kind"":""Carrier"",""grade"":""Common""}]}}]")]
    [TestCase("not json")]
    public void Parse_UnusableValue_Throws(string json)
    {
        Assert.Throws<InvalidDataException>(() => ProgressRepository.Parse(json));
    }
}
