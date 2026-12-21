using System.IO;
using NUnit.Framework;

// 서버 기획표의 값이 온전할 때만 받아들이는지 확인한다.
public class GameConfigTests
{
    private const double HireCostTolerance = 0.0001;
    private const string ValidJson = @"[{""version"":2,
        ""hire"":{""costIncrease"":3.25,""stageDecay"":0.81},
        ""stages"":[
            {""id"":""sugar"",""piecePrice"":1,""requiredStrength"":5,""bodyPrice"":50},
            {""id"":""donut"",""piecePrice"":2,""requiredStrength"":18,""bodyPrice"":360},
            {""id"":""melon"",""piecePrice"":4,""requiredStrength"":42,""bodyPrice"":1680},
            {""id"":""car"",""piecePrice"":8,""requiredStrength"":80,""bodyPrice"":6400},
            {""id"":""earth"",""piecePrice"":16,""requiredStrength"":139,""bodyPrice"":22240}],
        ""ants"":[
            {""id"":""carrier"",""cargo"":1,""strength"":1},
            {""id"":""strong"",""cargo"":0.75,""strength"":1.3}],
        ""grades"":[
            {""id"":""common"",""chance"":0.94,""cargoMultiplier"":1,""strengthMultiplier"":1},
            {""id"":""rare"",""chance"":0.05,""cargoMultiplier"":2.16,""strengthMultiplier"":2.02},
            {""id"":""legendary"",""chance"":0.01,""cargoMultiplier"":4.6656,""strengthMultiplier"":4.0804}],
        ""upgradePriceMultipliers"":[8,24,60]}]";

    [Test]
    public void Parse_ValidJson_KeepsServerValues()
    {
        var config = GameConfig.Parse(ValidJson);

        Assert.That(config.Version, Is.EqualTo(2));
        Assert.That(config.Hire.CostIncrease, Is.EqualTo(3.25));
        Assert.That(config.Stages[4].RequiredStrength, Is.EqualTo(139));
        Assert.That(config.Ants[1].Cargo, Is.EqualTo(0.75));
        Assert.That(config.Grades[2].StrengthMultiplier, Is.EqualTo(4.0804));
        Assert.That(config.UpgradePriceMultipliers, Is.EqualTo(new[] { 8, 24, 60 }));
    }

    [TestCase(@"""costIncrease"":3.25,", "", TestName = "Parse_MissingValue_Throws")]
    [TestCase(@"""bodyPrice"":360", @"""bodyPrice"":0", TestName = "Parse_ZeroPrice_Throws")]
    [TestCase("[8,24,60]", "[8,24]", TestName = "Parse_MissingRow_Throws")]
    [TestCase(@"""cargo"":0.75", @"""cargo"":""많이""", TestName = "Parse_WrongType_Throws")]
    public void Parse_BrokenJson_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse(json));
    }

    [TestCase(@"""chance"":0.05", @"""chance"":0.06", TestName = "Parse_ChancesNotSummingToOne_Throws")]
    [TestCase(@"""id"":""strong""", @"""id"":""giant""", TestName = "Parse_UnknownAntId_Throws")]
    [TestCase(@"""id"":""rare""", @"""id"":""epic""", TestName = "Parse_UnknownGradeId_Throws")]
    public void Parse_UnusableIds_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse(json));
    }

    [TestCase(0, 0, 1)]
    [TestCase(0, 1, 4.25)]
    [TestCase(1, 1, 7.265)]
    [TestCase(4, 2, 60.76859)]
    public void CreateRunRules_HireCost_FollowsServerValues(int stageIndex, int hireCount, double expected)
    {
        RunRules rules = GameConfig.Parse(ValidJson).CreateRunRules();

        Assert.AreEqual(expected, (double)rules.CalculateHireCost(stageIndex, hireCount).Amount, HireCostTolerance);
    }

    [Test]
    public void CreateRunRules_StageCount_MatchesZoomRule()
    {
        RunRules rules = GameConfig.Parse(ValidJson).CreateRunRules();

        Assert.AreEqual(rules.StageCount, ZoomRule.StageCount);
    }

    [TestCase(0, 50)]
    [TestCase(1, 360)]
    [TestCase(4, 22240)]
    public void CreateRunRules_BodyPrice_FollowsServerValues(int stageIndex, double expected)
    {
        RunRules rules = GameConfig.Parse(ValidJson).CreateRunRules();

        Assert.AreEqual(expected, (double)rules.GetBodyPrice(stageIndex).Amount);
    }

    [TestCase(93, AntGrade.Common)]
    [TestCase(94, AntGrade.Rare)]
    [TestCase(98, AntGrade.Rare)]
    [TestCase(99, AntGrade.Legendary)]
    public void CreateRunRules_Grade_FollowsServerChances(int percentRoll, AntGrade expected)
    {
        RunRules rules = GameConfig.Parse(ValidJson).CreateRunRules();

        Assert.AreEqual(expected, rules.GetGrade(percentRoll));
    }

    [Test]
    public void Parse_EmptyResponse_Throws()
    {
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse("[]"));
    }
}
