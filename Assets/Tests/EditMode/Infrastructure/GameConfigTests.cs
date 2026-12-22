using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

// 서버 기획표의 값이 온전할 때만 받아들이는지 확인한다.
public class GameConfigTests
{
    private static readonly ShopItem[] s_effectiveShopItems =
    {
        ShopItem.LeatherBag, ShopItem.HoneyRoad, ShopItem.SecondHole, ShopItem.Bargain
    };

    private const double HireCostTolerance = 0.0001;
    private const string ValidJson = @"[{""version"":2,
        ""hire"":{""costIncrease"":3.25,""stageDecay"":0.81},
        ""stages"":[
            {""id"":""sugar"",""piecePrice"":1,""requiredStrength"":5,""bodyPrice"":50,
                ""expandCost"":0,""cells"":10,""walkSeconds"":1.4},
            {""id"":""donut"",""piecePrice"":2,""requiredStrength"":18,""bodyPrice"":360,
                ""expandCost"":20,""cells"":20,""walkSeconds"":1.8},
            {""id"":""melon"",""piecePrice"":4,""requiredStrength"":42,""bodyPrice"":1680,
                ""expandCost"":600,""cells"":32,""walkSeconds"":2.2},
            {""id"":""car"",""piecePrice"":8,""requiredStrength"":80,""bodyPrice"":6400,
                ""expandCost"":8000,""cells"":48,""walkSeconds"":2.6},
            {""id"":""earth"",""piecePrice"":16,""requiredStrength"":139,""bodyPrice"":22240,
                ""expandCost"":60000,""cells"":64,""walkSeconds"":3.0}],
        ""ants"":[
            {""id"":""carrier"",""cargo"":1,""strength"":1},
            {""id"":""strong"",""cargo"":0.75,""strength"":1.3}],
        ""grades"":[
            {""id"":""common"",""chance"":0.94,""cargoMultiplier"":1,""strengthMultiplier"":1},
            {""id"":""rare"",""chance"":0.05,""cargoMultiplier"":2.16,""strengthMultiplier"":2.02},
            {""id"":""legendary"",""chance"":0.01,""cargoMultiplier"":4.6656,""strengthMultiplier"":4.0804}],
        ""upgradePriceMultipliers"":[8,24,60],
        ""heist"":{
          ""loots"": [
            {""openCost"": 0, ""placeCost"": 0, ""cells"": 1, ""pieces"": 12, ""piecePrice"": 1, ""biteSeconds"": 2.0, ""biteSpots"": 3},
            {""openCost"": 10, ""placeCost"": 12, ""cells"": 2, ""pieces"": 60, ""piecePrice"": 2, ""biteSeconds"": 2.4, ""biteSpots"": 6},
            {""openCost"": 90, ""placeCost"": 200, ""cells"": 4, ""pieces"": 400, ""piecePrice"": 6, ""biteSeconds"": 3.2, ""biteSpots"": 10},
            {""openCost"": 1000, ""placeCost"": 2000, ""cells"": 8, ""pieces"": 1200, ""piecePrice"": 18, ""biteSeconds"": 4.8, ""biteSpots"": 16},
            {""openCost"": 10000, ""placeCost"": 0, ""cells"": 16, ""pieces"": 8000, ""piecePrice"": 30, ""biteSeconds"": 7.0, ""biteSpots"": 30}
          ],
          ""purchases"": {
            ""Worker"": {""firstCost"": 4, ""costGrowth"": 1.2, ""maxCount"": 28, ""stageIndex"": 0},
            ""Collector"": {""firstCost"": 130, ""costGrowth"": 2.5, ""maxCount"": 5, ""stageIndex"": 1},
            ""Soldier"": {""firstCost"": 300, ""costGrowth"": 1.25, ""maxCount"": 10, ""stageIndex"": 2},
            ""HoneyPot"": {""firstCost"": 300, ""costGrowth"": 1.6, ""maxCount"": 5, ""stageIndex"": 2},
            ""Winged"": {""firstCost"": 2000, ""costGrowth"": 1.3, ""maxCount"": 8, ""stageIndex"": 3},
            ""Jaw"": {""firstCost"": 25, ""costGrowth"": 1.8, ""maxCount"": 8, ""stageIndex"": 0},
            ""Walk"": {""firstCost"": 35, ""costGrowth"": 2, ""maxCount"": 6, ""stageIndex"": 0},
            ""Mouth"": {""firstCost"": 90, ""costGrowth"": 3, ""maxCount"": 5, ""stageIndex"": 0},
            ""Crit"": {""firstCost"": 80, ""costGrowth"": 2, ""maxCount"": 5, ""stageIndex"": 1},
            ""HoleWidth"": {""firstCost"": 30, ""costGrowth"": 3.2, ""maxCount"": 6, ""stageIndex"": 0},
            ""Errand"": {""firstCost"": 600, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 2},
            ""Boss"": {""firstCost"": 6000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 3}
          },
          ""shopItems"": [
            {""item"": ""LeatherBag"", ""category"": ""Equipment"", ""firstCost"": 150, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""SteelTeeth"", ""category"": ""Equipment"", ""firstCost"": 1200, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""WheelShoes"", ""category"": ""Equipment"", ""firstCost"": 4000, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""HoneyRoad"", ""category"": ""Map"", ""firstCost"": 1500, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""SecondHole"", ""category"": ""Map"", ""firstCost"": 5000, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""Slide"", ""category"": ""Map"", ""firstCost"": 12000, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""Bargain"", ""category"": ""Rule"", ""firstCost"": 500, ""costGrowth"": 2.7, ""maxCount"": 5},
            {""item"": ""Ledger"", ""category"": ""Rule"", ""firstCost"": 200, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""GoldenOrder"", ""category"": ""Rule"", ""firstCost"": 2000, ""costGrowth"": 1, ""maxCount"": 1},
            {""item"": ""BottomDeal"", ""category"": ""Rule"", ""firstCost"": 5000, ""costGrowth"": 1, ""maxCount"": 1}
          ],
          ""tuning"": {
            ""startingWorkerCount"": 2,
            ""placeIntervalSeconds"": 0.15,
            ""jawSpeedPerLevel"": 0.25,
            ""walkSpeedPerLevel"": 0.2,
            ""critChancePerLevel"": 0.05,
            ""critMultiplier"": 3,
            ""soldierBiteAmount"": 4,
            ""soldierBiteTimeRatio"": 1.6,
            ""wingedWalkTimeRatio"": 0.4,
            ""honeyRoadSpeedRatio"": 1.25,
            ""holePerSecond"": 1.2,
            ""holeWidthRate"": 0.7,
            ""honeyPotRate"": 0.6,
            ""secondHoleRate"": 1.5,
            ""holeBacklogLimit"": 3,
            ""collectorPiecesPerSecond"": 4.8,
            ""bargainRatePerCount"": 0.1,
            ""bagBiteAmount"": 1,
            ""carriesToEvolve"": 5,
            ""sugarWalkSpeedRatio"": 1.3,
            ""stickyBiteAmount"": 1,
            ""merchantLiftRatio"": 3,
            ""ironJawBiteTimeRatio"": 0.5,
            ""liftStrength"": 1.6,
            ""soldierLiftStrength"": 4,
            ""liftStrengthPerMouth"": 0.5,
            ""liftStartSeconds"": 1.2,
            ""liftWalkRatio"": 1.5,
            ""bossDelaySeconds"": 0.2
          }
        }}]";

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

    [Test]
    public void Parse_ValidJson_BuildsSpecHeistPrices()
    {
        HeistPriceTable prices = GameConfig.Parse(ValidJson).HeistPrices;
        HeistPriceTable expected = HeistTestPrices.Create();
        expected.ShopItems = expected.ShopItems.Where(spec => s_effectiveShopItems.Contains(spec.Item)).ToArray();

        Assert.That(JsonConvert.SerializeObject(prices), Is.EqualTo(JsonConvert.SerializeObject(expected)));
    }

    [Test]
    public void Parse_ValidJson_MarketOffersOnlyEffectiveItems()
    {
        BlackMarket market = new(GameConfig.Parse(ValidJson).HeistPrices.ShopItems, new Random(1));
        var offers = new HashSet<ShopItem>();

        foreach (ShopCategory category in Enum.GetValues(typeof(ShopCategory)))
        {
            while (market.FindOffer(category) is ShopItem offer)
            {
                offers.Add(offer);
                market.Take(category);
            }
        }

        Assert.That(offers, Is.EquivalentTo(s_effectiveShopItems));
        Assert.That(market.GetCount(ShopItem.Bargain), Is.EqualTo(5));
    }

    [TestCase(@"""heist"":", @"""other"":", TestName = "Parse_MissingHeist_Throws")]
    [TestCase(@"""openCost"": 0, ", "", TestName = "Parse_MissingZeroableValue_Throws")]
    [TestCase(@", ""stageIndex"": 3}", "}", TestName = "Parse_MissingStageIndex_Throws")]
    [TestCase(@"""cells"":32,", "", TestName = "Parse_MissingStageValue_Throws")]
    [TestCase(@"""expandCost"":20,", @"""expandCost"":0,", TestName = "Parse_ZeroExpandCost_Throws")]
    [TestCase(@"""openCost"": 10,", @"""openCost"": 0,", TestName = "Parse_ZeroOpenCost_Throws")]
    [TestCase(@"""placeCost"": 2000", @"""placeCost"": 0", TestName = "Parse_ZeroPlaceCost_Throws")]
    [TestCase(@"""holePerSecond"": 1.2", @"""holePerSecond"": 0", TestName = "Parse_ZeroTuning_Throws")]
    [TestCase(@"""Boss""", @"""99""", TestName = "Parse_UnknownPurchase_Throws")]
    [TestCase(@"""item"": ""Slide""", @"""item"": ""Ledger""", TestName = "Parse_DuplicateShopItem_Throws")]
    public void Parse_BrokenHeistValues_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse(json));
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
