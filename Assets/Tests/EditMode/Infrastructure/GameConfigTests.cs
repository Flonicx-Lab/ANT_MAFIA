using System;
using System.Collections.Generic;
using System.IO;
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
            {""id"":""sugar"",""expandCost"":0,""seizeAntCount"":0,""cells"":10,""walkSeconds"":1.4},
            {""id"":""donut"",""expandCost"":20,""seizeAntCount"":2,""cells"":20,""walkSeconds"":1.8},
            {""id"":""melon"",""expandCost"":600,""seizeAntCount"":5,""cells"":32,""walkSeconds"":2.2},
            {""id"":""car"",""expandCost"":8000,""seizeAntCount"":8,""cells"":48,""walkSeconds"":2.6},
            {""id"":""earth"",""expandCost"":60000,""seizeAntCount"":12,""cells"":64,""walkSeconds"":3.0}],
        ""heist"":{
          ""loots"": [
            {""openCost"": 0, ""placeCost"": 1, ""cells"": 1, ""pieces"": 12, ""piecePrice"": 1, ""biteSeconds"": 2.0, ""biteSpots"": 3, ""liftWeightRatio"": 1, ""pieceWeightRatio"": 1, ""holeBlockSeconds"": 0.2, ""autoLiftStageIndex"": 1},
            {""openCost"": 22, ""placeCost"": 12, ""cells"": 2, ""pieces"": 60, ""piecePrice"": 2, ""biteSeconds"": 2.4, ""biteSpots"": 6, ""liftWeightRatio"": 1.1, ""pieceWeightRatio"": 1.15, ""holeBlockSeconds"": 0.4, ""autoLiftStageIndex"": 2},
            {""openCost"": 290, ""placeCost"": 200, ""cells"": 4, ""pieces"": 400, ""piecePrice"": 6, ""biteSeconds"": 3.2, ""biteSpots"": 10, ""liftWeightRatio"": 1.25, ""pieceWeightRatio"": 1.35, ""holeBlockSeconds"": 1, ""autoLiftStageIndex"": 3},
            {""openCost"": 3000, ""placeCost"": 2000, ""cells"": 8, ""pieces"": 1200, ""piecePrice"": 18, ""biteSeconds"": 4.8, ""biteSpots"": 16, ""liftWeightRatio"": 1.5, ""pieceWeightRatio"": 1.6, ""holeBlockSeconds"": 2, ""autoLiftStageIndex"": null},
            {""openCost"": 10000, ""placeCost"": 0, ""cells"": 16, ""pieces"": 8000, ""piecePrice"": 30, ""biteSeconds"": 7.0, ""biteSpots"": 30, ""liftWeightRatio"": 2, ""pieceWeightRatio"": 1.8, ""holeBlockSeconds"": 0, ""autoLiftStageIndex"": null}
          ],
          ""sideLoots"": [
            {""openCost"":8,""placeCost"":5,""cells"":1,""pieces"":24,""piecePrice"":1,""biteSeconds"":2,""biteSpots"":3,""liftWeightRatio"":1,""pieceWeightRatio"":1,""holeBlockSeconds"":0.2},
            {""openCost"":60,""placeCost"":40,""cells"":2,""pieces"":60,""piecePrice"":4,""biteSeconds"":1,""biteSpots"":1,""liftWeightRatio"":1.3,""pieceWeightRatio"":1,""holeBlockSeconds"":0.6},
            {""openCost"":500,""placeCost"":250,""cells"":3,""pieces"":240,""piecePrice"":7,""biteSeconds"":3,""biteSpots"":8,""liftWeightRatio"":1.25,""pieceWeightRatio"":1.2,""holeBlockSeconds"":0.8},
            {""openCost"":5000,""placeCost"":1500,""cells"":4,""pieces"":600,""piecePrice"":12,""biteSeconds"":4.8,""biteSpots"":12,""liftWeightRatio"":1,""pieceWeightRatio"":1,""holeBlockSeconds"":0}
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
            ""aromaRadius"": 3,
            ""aromaSpeedRatio"": 1.6,
            ""honeyRadius"": 3,
            ""honeySeconds"": 8,
            ""honeySpeedRatio"": 1.5,
            ""startingWorkerCount"": 2,
            ""tributePeriodSeconds"": 30,
            ""tributeCostRatio"": 0.05,
            ""safeInterestRatio"": 0.1,
            ""placeIntervalSeconds"": 0.15,
            ""jawSpeedPerLevel"": 0.25,
            ""walkSpeedPerLevel"": 0.2,
            ""critChancePerLevel"": 0.05,
            ""critMultiplier"": 3,
            ""soldierBiteAmount"": 4,
            ""soldierBiteTimeRatio"": 1.6,
            ""wingedWalkTimeRatio"": 0.4,
            ""honeyRoadSpeedRatio"": 1.25,
            ""holePerSecond"": 1.3,
            ""holeWidthRate"": 0.7,
            ""honeyPotRate"": 0.6,
            ""secondHoleRate"": 1.5,
            ""holeBacklogLimit"": 3,
            ""collectorPiecesPerSecond"": 4.8,
            ""bargainRatePerCount"": 0.1,
            ""bagBiteAmount"": 1,
            ""steelTeethBiteAmount"": 1,
            ""wheelShoesWalkTimeRatio"": 0.5,
            ""slideWalkRatio"": 0.5,
            ""slideRollSeconds"": 1.2,
            ""theftsToGold"": 3,
            ""goldenPriceRatio"": 3,
            ""carriesToEvolve"": 5,
            ""sugarWalkSpeedRatio"": 1.3,
            ""stickyBiteAmount"": 1,
            ""merchantLiftRatio"": 3,
            ""ironJawBiteTimeRatio"": 0.5,
            ""liftStrength"": 2,
            ""soldierLiftStrength"": 4,
            ""liftStrengthPerMouth"": 0.5,
            ""liftStartSeconds"": 1.2,
            ""liftWalkRatio"": 1.5,
            ""bossDelaySeconds"": 0.2,
            ""cardFirstPieces"": 44,
            ""cardPieceGrowth"": 2.05,
            ""cardSlotCount"": 6,
            ""chargePeriodSeconds"": 12,
            ""chargeSeconds"": 3,
            ""chargeSpeedRatio"": 2,
            ""raidPeriodSeconds"": 10,
            ""raidPieceRatio"": 0.05,
            ""shotPeriodSeconds"": 8,
            ""shotPieceRatio"": 0.03,
            ""tunnelPeriodSeconds"": 15,
            ""tunnelSeconds"": 5,
            ""tunnelPerSecond"": 1.2,
            ""sweepPeriodSeconds"": 10,
            ""dominoPieceRatio"": 0.25,
            ""flightSeconds"": 0.8,
            ""overtimeSpeedRatio"": 1.1,
            ""jawsBiteTimeRatio"": 0.9,
            ""cardGoldChance"": 0.1,
            ""cardGoldMultiplier"": 3,
            ""shovelPerSecond"": 1,
            ""bundleMoneyRatio"": 1.15,
            ""capoMergeCount"": 5,
            ""capoLimit"": 5,
            ""capoWorkRatio"": 6,
            ""capoNearBiteRatio"": 1.25,
            ""mightLiftRatio"": 1.2,
            ""synergyAntCount"": 5,
            ""rushExtendSeconds"": 0.1,
            ""rushLimitSeconds"": 6,
            ""endlessRushSpeedRatio"": 2.5,
            ""quakePieceRatio"": 0.15,
            ""crackSeconds"": 5,
            ""crackBiteRatio"": 2,
            ""allOutSeconds"": 8,
            ""allOutBiteRatio"": 2,
            ""premiumSeconds"": 10,
            ""premiumPriceRatio"": 2,
            ""whistleSeconds"": 5,
            ""whistleSpeedRatio"": 1.5
          }
        }}]";

    [Test]
    public void Parse_ValidJson_KeepsServerValues()
    {
        var config = GameConfig.Parse(ValidJson);

        Assert.That(config.Version, Is.EqualTo(2));
        Assert.That(config.Stages.Count, Is.EqualTo(5));
        Assert.That(config.Stages[4].ExpandCost, Is.EqualTo(60000));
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
    [TestCase(@"""openCost"": 22,", @"""openCost"": 0,", TestName = "Parse_ZeroOpenCost_Throws")]
    [TestCase(@"""placeCost"": 2000", @"""placeCost"": 0", TestName = "Parse_ZeroPlaceCost_Throws")]
    [TestCase(@", ""liftWeightRatio"": 1.1", "", TestName = "Parse_MissingLiftWeight_Throws")]
    [TestCase(@", ""pieceWeightRatio"": 1.6", "", TestName = "Parse_MissingPieceWeight_Throws")]
    [TestCase(@"""pieceWeightRatio"": 1.6", @"""pieceWeightRatio"": 0", TestName = "Parse_ZeroPieceWeight_Throws")]
    [TestCase(@"""holeBlockSeconds"": 0.4", @"""holeBlockSeconds"": -1", TestName = "Parse_NegativeHoleBlock_Throws")]
    [TestCase(@"""holePerSecond"": 1.3", @"""holePerSecond"": 0", TestName = "Parse_ZeroTuning_Throws")]
    [TestCase(@"""Boss""", @"""99""", TestName = "Parse_UnknownPurchase_Throws")]
    [TestCase(@"""item"": ""Slide""", @"""item"": ""Ledger""", TestName = "Parse_DuplicateShopItem_Throws")]
    public void Parse_BrokenHeistValues_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse(json));
    }

    [TestCase(@"""version"":2,", "", TestName = "Parse_MissingValue_Throws")]
    [TestCase(@"""version"":2,", @"""version"":0,", TestName = "Parse_ZeroVersion_Throws")]
    [TestCase(@"{""id"":""donut"",""expandCost"":20,""seizeAntCount"":2,""cells"":20,""walkSeconds"":1.8},", "",
        TestName = "Parse_MissingStage_Throws")]
    [TestCase(@"""cells"":20,", @"""cells"":""많이"",", TestName = "Parse_WrongType_Throws")]
    public void Parse_BrokenJson_Throws(string original, string broken)
    {
        string json = ValidJson.Replace(original, broken);

        Assert.That(json, Is.Not.EqualTo(ValidJson));
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse(json));
    }

    [Test]
    public void Parse_EmptyResponse_Throws()
    {
        Assert.Throws<InvalidDataException>(() => GameConfig.Parse("[]"));
    }
}
