using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

// 서버 기획표의 값이 온전할 때만 받아들이는지 확인한다.
public class GameConfigTests
{
    // 암시장 물건 열 가지를 모두 판다.
    private static readonly ShopItem[] s_effectiveShopItems =
    {
        ShopItem.LeatherBag, ShopItem.SteelTeeth, ShopItem.WheelShoes, ShopItem.HoneyRoad, ShopItem.SecondHole,
        ShopItem.Slide, ShopItem.Bargain, ShopItem.Ledger, ShopItem.GoldenOrder, ShopItem.BottomDeal
    };

    private const string ValidJson = @"[{""version"":2,
        ""stages"":[
            {""id"":""sugar"",""expandCost"":0,""seizeAntCount"":0,""cells"":10,""walkSeconds"":1},
            {""id"":""donut"",""expandCost"":25,""seizeAntCount"":5,""cells"":20,""walkSeconds"":1.6},
            {""id"":""melon"",""expandCost"":320,""seizeAntCount"":16,""cells"":32,""walkSeconds"":2},
            {""id"":""car"",""expandCost"":3000,""seizeAntCount"":30,""cells"":48,""walkSeconds"":7.8},
            {""id"":""earth"",""expandCost"":45000,""seizeAntCount"":65,""cells"":64,""walkSeconds"":3}],
        ""heist"":{
          ""loots"": [
            {""cells"": 1, ""pieces"": 12, ""openCost"": 0, ""biteSpots"": 3, ""placeCost"": 1, ""piecePrice"": 1, ""biteSeconds"": 4.6, ""liftWeightRatio"": 0.6, ""holeBlockSeconds"": 0.05, ""pieceWeightRatio"": 1, ""autoLiftStageIndex"": 1},
            {""cells"": 2, ""pieces"": 60, ""openCost"": 22, ""biteSpots"": 6, ""placeCost"": 12, ""piecePrice"": 2, ""biteSeconds"": 3, ""liftWeightRatio"": 0.8, ""holeBlockSeconds"": 0.2, ""pieceWeightRatio"": 1.15, ""autoLiftStageIndex"": 2},
            {""cells"": 4, ""pieces"": 400, ""openCost"": 300, ""biteSpots"": 10, ""placeCost"": 270, ""piecePrice"": 6.5, ""biteSeconds"": 12, ""liftWeightRatio"": 3, ""holeBlockSeconds"": 1, ""pieceWeightRatio"": 1.35, ""autoLiftStageIndex"": 3},
            {""cells"": 8, ""pieces"": 1200, ""openCost"": 1600, ""biteSpots"": 16, ""placeCost"": 1300, ""piecePrice"": 15, ""biteSeconds"": 9.7, ""liftWeightRatio"": 3.5, ""holeBlockSeconds"": 2, ""pieceWeightRatio"": 1.6, ""autoLiftStageIndex"": null},
            {""cells"": 16, ""pieces"": 54000, ""openCost"": 220000, ""biteSpots"": 30, ""placeCost"": 0, ""piecePrice"": 20, ""biteSeconds"": 3, ""liftWeightRatio"": 2, ""holeBlockSeconds"": 0, ""pieceWeightRatio"": 1.8, ""autoLiftStageIndex"": null}
          ],
          ""sideLoots"": [
            {""cells"":1,""pieces"":24,""openCost"":8,""biteSpots"":3,""placeCost"":5,""piecePrice"":1,""biteSeconds"":2,""liftWeightRatio"":1,""holeBlockSeconds"":0.2,""pieceWeightRatio"":1},
            {""cells"":2,""pieces"":60,""openCost"":60,""biteSpots"":1,""placeCost"":38,""piecePrice"":2.5,""biteSeconds"":1,""liftWeightRatio"":1.3,""holeBlockSeconds"":0.6,""pieceWeightRatio"":1},
            {""cells"":3,""pieces"":240,""openCost"":500,""biteSpots"":8,""placeCost"":350,""piecePrice"":7,""biteSeconds"":3,""liftWeightRatio"":1.25,""holeBlockSeconds"":0.8,""pieceWeightRatio"":1.2},
            {""cells"":4,""pieces"":600,""openCost"":5000,""biteSpots"":12,""placeCost"":2200,""piecePrice"":12,""biteSeconds"":4.8,""liftWeightRatio"":1,""holeBlockSeconds"":0,""pieceWeightRatio"":1}
          ],
          ""purchases"": {
            ""Worker"": {""firstCost"": 4, ""costGrowth"": 1.25, ""maxCount"": 21, ""stageIndex"": 0, ""countPerStage"": 7},
            ""Collector"": {""firstCost"": 70, ""costGrowth"": 10.5, ""maxCount"": 2, ""stageIndex"": 1, ""countPerStage"": 1},
            ""Soldier"": {""firstCost"": 900, ""costGrowth"": 2.4, ""maxCount"": 4, ""stageIndex"": 2, ""countPerStage"": 2},
            ""HoneyPot"": {""firstCost"": 220, ""costGrowth"": 20, ""maxCount"": 3, ""stageIndex"": 2, ""countPerStage"": 1},
            ""Winged"": {""firstCost"": 9000, ""costGrowth"": 1.8, ""maxCount"": 3, ""stageIndex"": 3, ""countPerStage"": 2},
            ""Jaw"": {""firstCost"": 5, ""costGrowth"": 7.6, ""maxCount"": 5, ""stageIndex"": 0, ""countPerStage"": 1},
            ""Walk"": {""firstCost"": 30, ""costGrowth"": 3.5, ""maxCount"": 5, ""stageIndex"": 1, ""countPerStage"": 2},
            ""Mouth"": {""firstCost"": 400, ""costGrowth"": 2.8, ""maxCount"": 5, ""stageIndex"": 2, ""countPerStage"": 2},
            ""Crit"": {""firstCost"": 6, ""costGrowth"": 7.4, ""maxCount"": 5, ""stageIndex"": 0, ""countPerStage"": 1},
            ""HoleWidth"": {""firstCost"": 90, ""costGrowth"": 8, ""maxCount"": 4, ""stageIndex"": 1, ""countPerStage"": 1},
            ""Errand"": {""firstCost"": 400, ""costGrowth"": 6, ""maxCount"": 4, ""stageIndex"": 0, ""countPerStage"": 4},
            ""Boss"": {""firstCost"": 45000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 0, ""countPerStage"": 1}
          },
          ""trainings"": {
            ""SoldierTraining"": {""firstCost"": 500, ""costGrowth"": 4.5, ""maxCount"": 3, ""stageIndex"": 2, ""countPerStage"": 1},
            ""WingedTraining"": {""firstCost"": 2500, ""costGrowth"": 2.4, ""maxCount"": 3, ""stageIndex"": 3, ""countPerStage"": 2},
            ""CollectorTraining"": {""firstCost"": 600, ""costGrowth"": 7, ""maxCount"": 3, ""stageIndex"": 2, ""countPerStage"": 1},
            ""HoneyPotTraining"": {""firstCost"": 400, ""costGrowth"": 5.5, ""maxCount"": 3, ""stageIndex"": 2, ""countPerStage"": 1}
          },
          ""shopItems"": [
            {""item"": ""LeatherBag"", ""category"": ""Equipment"", ""firstCost"": 70, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 1},
            {""item"": ""SteelTeeth"", ""category"": ""Equipment"", ""firstCost"": 1100, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 2},
            {""item"": ""WheelShoes"", ""category"": ""Equipment"", ""firstCost"": 12000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 3},
            {""item"": ""SecondHole"", ""category"": ""Map"", ""firstCost"": 1500, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 2},
            {""item"": ""HoneyRoad"", ""category"": ""Map"", ""firstCost"": 17000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 3},
            {""item"": ""Slide"", ""category"": ""Map"", ""firstCost"": 18000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 3},
            {""item"": ""Bargain"", ""category"": ""Rule"", ""firstCost"": 800, ""costGrowth"": 6, ""maxCount"": 2, ""stageIndex"": 2},
            {""item"": ""Ledger"", ""category"": ""Rule"", ""firstCost"": 80, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 1},
            {""item"": ""GoldenOrder"", ""category"": ""Rule"", ""firstCost"": 1000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 2},
            {""item"": ""BottomDeal"", ""category"": ""Rule"", ""firstCost"": 14000, ""costGrowth"": 1, ""maxCount"": 1, ""stageIndex"": 3}
          ],
          ""tuning"": {
            ""startingWorkerCount"": 2,
            ""placeIntervalSeconds"": 0.15,
            ""errandRestSeconds"": [8, 5, 3, 1.5],
            ""jawSpeedPerLevel"": 0.5,
            ""walkSpeedPerLevel"": 0.2,
            ""critChancePerLevel"": 0.1,
            ""critMultiplier"": 3,
            ""soldierBiteAmount"": 3,
            ""soldierBiteTimeRatio"": 0.5,
            ""wingedWalkTimeRatio"": 0.25,
            ""honeyRoadPacePerAnt"": 0.1,
            ""honeyRoadPaceLimit"": 2.5,
            ""holePerSecond"": 1.3,
            ""honeyPotRate"": 1.5,
            ""secondHoleWalkRatio"": 0.5,
            ""holeBacklogLimit"": 3,
            ""collectorPiecesPerSecondByCount"": [8, 28],
            ""bargainRatePerCount"": 0.25,
            ""teethPacePerBiter"": 0.08,
            ""teethPaceLimit"": 2,
            ""wheelShoesWalkTimeRatio"": 0.3,
            ""slideLiftRatio"": 0.35,
            ""theftsToGold"": 2,
            ""goldenPriceRatio"": 3,
            ""carriesToEvolve"": 7,
            ""sugarWalkSpeedRatio"": 1.3,
            ""stickyBiteAmount"": 1,
            ""merchantLiftRatio"": 3,
            ""ironJawBiteTimeRatio"": 0.5,
            ""liftStrength"": 1,
            ""soldierLiftStrength"": 4,
            ""liftStrengthPerMouth"": 0.35,
            ""liftStartSeconds"": 1.2,
            ""liftWalkRatio"": 1.5,
            ""bossDelaySeconds"": 1,
            ""aromaRadius"": 3,
            ""aromaSpeedRatio"": 1.6,
            ""honeyRadius"": 3,
            ""honeySeconds"": 8,
            ""honeySpeedRatio"": 1.5,
            ""soldierBitePerTraining"": 1,
            ""soldierFightPerTraining"": 3,
            ""wingedBitePerTraining"": 1,
            ""collectorRatePerTraining"": 0.8,
            ""honeyPotRatePerTraining"": 0.5,
            ""tributePeriodSeconds"": 30,
            ""tributeCostRatio"": 0.05,
            ""safeInterestRatio"": 0.1,
            ""capoMergeCount"": 5,
            ""capoLimit"": 5,
            ""capoWorkRatio"": 6,
            ""capoFirstCost"": 30,
            ""capoCostGrowth"": 5,
            ""capoCrewPaceRatio"": 1.5,
            ""collectorKeepUpRatio"": 1.2,
            ""collectorKeepUpPerLevel"": 0.15,
            ""cardFirstPieces"": 44,
            ""cardPieceGrowth"": 2.05,
            ""cardSlotCount"": 6,
            ""chargePeriodSeconds"": 12,
            ""chargeSeconds"": 3,
            ""chargeSpeedRatio"": 2,
            ""raidPeriodSeconds"": 10,
            ""raidPieceRatio"": 0.02,
            ""shotPeriodSeconds"": 8,
            ""shotPieceRatio"": 0.01,
            ""tunnelPeriodSeconds"": 15,
            ""tunnelSeconds"": 5,
            ""tunnelPerSecond"": 1.2,
            ""dominoPieceRatio"": 0.1,
            ""flightSeconds"": 0.8,
            ""overtimeSpeedRatio"": 1.1,
            ""jawsBiteTimeRatio"": 0.9,
            ""cardGoldChance"": 0.1,
            ""cardGoldMultiplier"": 3,
            ""shovelPerSecond"": 1,
            ""mightLiftRatio"": 1.2,
            ""synergyAntCount"": 5,
            ""rushExtendSeconds"": 0.1,
            ""rushLimitSeconds"": 6,
            ""endlessRushSpeedRatio"": 2.5,
            ""quakePieceRatio"": 0.06,
            ""crackSeconds"": 5,
            ""crackBiteRatio"": 2,
            ""allOutSeconds"": 8,
            ""allOutBiteRatio"": 2,
            ""premiumSeconds"": 10,
            ""premiumPriceRatio"": 2,
            ""whistleSeconds"": 5,
            ""whistleSpeedRatio"": 1.5,
            ""commandPeriodSeconds"": 10,
            ""commandSeconds"": 4,
            ""commandBiteRatio"": 1.5,
            ""loyaltyFightRatio"": 1.1,
            ""firstAidTimeRatio"": 0.5,
            ""backDealTollRatio"": 0.8
          }
        }}]";

    [Test]
    public void Parse_ValidJson_KeepsServerValues()
    {
        var config = GameConfig.Parse(ValidJson);

        Assert.That(config.Version, Is.EqualTo(2));
        Assert.That(config.Stages.Count, Is.EqualTo(5));
        Assert.That(config.Stages[4].ExpandCost, Is.EqualTo(45000));
    }

    // 옛 값이 그대로 있는 서버 행도 읽어야 되돌릴 수 있다.
    [Test]
    public void Parse_ResponseWithUnusedValues_Ignores()
    {
        string json = ValidJson.Replace(@"""version"":2,", @"""version"":2,""hire"":{""costIncrease"":0},""ants"":[],");

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.That(GameConfig.Parse(json).Version, Is.EqualTo(2));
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
        BlackMarket market = HeistTestPrices.CreateMarket(GameConfig.Parse(ValidJson).HeistPrices, new Random(1));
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
        Assert.That(market.GetCount(ShopItem.Bargain), Is.EqualTo(2));
    }

    [TestCase(@"""heist"":", @"""other"":", TestName = "Parse_MissingHeist_Throws")]
    [TestCase(@"""openCost"": 0, ", "", TestName = "Parse_MissingZeroableValue_Throws")]
    [TestCase(@", ""stageIndex"": 3}", "}", TestName = "Parse_MissingStageIndex_Throws")]
    [TestCase(@"""cells"":32,", "", TestName = "Parse_MissingStageValue_Throws")]
    [TestCase(@"""expandCost"":25,", @"""expandCost"":0,", TestName = "Parse_ZeroExpandCost_Throws")]
    [TestCase(@"""openCost"": 22,", @"""openCost"": 0,", TestName = "Parse_ZeroOpenCost_Throws")]
    [TestCase(@"""placeCost"": 1300", @"""placeCost"": 0", TestName = "Parse_ZeroPlaceCost_Throws")]
    [TestCase(@", ""liftWeightRatio"": 0.8", "", TestName = "Parse_MissingLiftWeight_Throws")]
    [TestCase(@", ""pieceWeightRatio"": 1.6", "", TestName = "Parse_MissingPieceWeight_Throws")]
    [TestCase(@"""pieceWeightRatio"": 1.6", @"""pieceWeightRatio"": 0", TestName = "Parse_ZeroPieceWeight_Throws")]
    [TestCase(@"""holeBlockSeconds"": 0.2", @"""holeBlockSeconds"": -1", TestName = "Parse_NegativeHoleBlock_Throws")]
    [TestCase(@"""holePerSecond"": 1.3,", @"""holePerSecond"": 0,", TestName = "Parse_ZeroTuning_Throws")]
    [TestCase(@"""collectorPiecesPerSecondByCount"": [8, 28]", @"""collectorPiecesPerSecondByCount"": [8]",
        TestName = "Parse_MissingCollectorStep_Throws")]
    [TestCase(@"""Boss""", @"""99""", TestName = "Parse_UnknownPurchase_Throws")]
    [TestCase(@"""SoldierTraining""", @"""Worker""", TestName = "Parse_MissingTraining_Throws")]
    [TestCase(@", ""countPerStage"": 7", "", TestName = "Parse_MissingCountPerStage_Throws")]
    [TestCase(@"""item"": ""Slide""", @"""item"": ""Ledger""", TestName = "Parse_DuplicateShopItem_Throws")]
    public void Parse_BrokenHeistValues_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<BrokenDataException>(() => GameConfig.Parse(json));
    }

    // 게임이 서버 값보다 먼저 올라가도 열려야 한다.
    [Test]
    public void Parse_WithoutNewValues_UsesValuesInGame()
    {
        string json = ValidJson.Replace(@"""capoFirstCost"": 30,", "").Replace(@"""capoCostGrowth"": 5,", "")
            .Replace(@"""capoCrewPaceRatio"": 1.5,", "").Replace(@"""collectorKeepUpRatio"": 1.2,", "")
            .Replace(@"""collectorKeepUpPerLevel"": 0.15,", "");
        HeistTuning tuning = GameConfig.Parse(json).HeistPrices.Tuning;

        Assert.That(json, Does.Not.Contain("capoFirstCost").And.Not.Contain("capoCostGrowth"));
        Assert.That(json, Does.Not.Contain("capoCrewPaceRatio").And.Not.Contain("collectorKeepUp"));
        Assert.That(tuning.CapoFirstCost, Is.EqualTo(30m));
        Assert.That(tuning.CapoCostGrowth, Is.EqualTo(5m));
        Assert.That(tuning.CapoCrewPaceRatio, Is.EqualTo(1.5));
        Assert.That(tuning.CollectorKeepUpRatio, Is.EqualTo(1.2m));
        Assert.That(tuning.CollectorKeepUpPerLevel, Is.EqualTo(0.15m));
    }

    [Test]
    public void Parse_WithHenchmen_UsesServerValues()
    {
        string values = string.Join(",", typeof(HenchmanTuning).GetProperties().Select(property => $"\"{property.Name}\":7"));
        string json = ValidJson.Replace(@"""heist"":{", $"\"heist\":{{\"henchmen\":{{{values}}},");
        string broken = json.Replace("\"StagCost\":7", "\"StagCost\":0");

        Assert.That(GameConfig.Parse(json).HeistPrices.Henchmen.StagCost, Is.EqualTo(7m));
        Assert.That(broken, Is.Not.EqualTo(json));
        Assert.Throws<BrokenDataException>(() => GameConfig.Parse(broken));
    }

    [TestCase(@"""version"":2,", "", TestName = "Parse_MissingValue_Throws")]
    [TestCase(@"""version"":2,", @"""version"":0,", TestName = "Parse_ZeroVersion_Throws")]
    [TestCase(@"{""id"":""donut"",""expandCost"":25,""seizeAntCount"":5,""cells"":20,""walkSeconds"":1.6},", "",
        TestName = "Parse_MissingStage_Throws")]
    [TestCase(@"""cells"":20,", @"""cells"":""많이"",", TestName = "Parse_WrongType_Throws")]
    public void Parse_BrokenJson_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<BrokenDataException>(() => GameConfig.Parse(json));
    }

    [Test]
    public void Parse_EmptyResponse_Throws()
    {
        Assert.Throws<BrokenDataException>(() => GameConfig.Parse("[]"));
    }
}
