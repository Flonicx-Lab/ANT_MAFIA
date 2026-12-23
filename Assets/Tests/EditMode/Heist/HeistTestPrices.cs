using System;
using System.Collections.Generic;
using System.Linq;

// 확정 스펙의 값으로 채운 시험용 가격표를 만든다.
public static class HeistTestPrices
{
    private static readonly double[] s_liftWeightRatios = { 0.6, 0.8, 3, 3.5, 2, 1, 1.3, 1.25, 1 };

    private static readonly (double PieceWeightRatio, double HoleBlockSeconds)[] s_blockRules =
    {
        (1, 0.05), (1.15, 0.2), (1.35, 1), (1.6, 2), (1.8, 0),
        (1, 0.2), (1, 0.6), (1.2, 0.8), (1, 0)
    };

    public static HeistPriceTable Create()
    {
        return new HeistPriceTable
        {
            Stages = new[]
            {
                Stage(0m, 0, 10, 1), Stage(15m, 9, 20, 1), Stage(400m, 16, 32, 1.5),
                Stage(3500m, 31, 48, 4.8), Stage(18000m, 34, 64, 3)
            },
            Loots = new[]
            {
                Loot(0m, 1m, 1, 12, 1m, 4.6, 3), Loot(22m, 12m, 2, 60, 2m, 3, 6),
                Loot(300m, 270m, 4, 400, 6.5m, 28, 10), Loot(1600m, 1300m, 8, 1200, 15m, 18, 16),
                Loot(40000m, 0m, 16, 24000, 20m, 3, 30),
                Loot(8m, 5m, 1, 24, 1m, 2.0, 3), Loot(60m, 60m, 2, 60, 4m, 1.0, 1),
                Loot(500m, 350m, 3, 240, 7m, 3.0, 8), Loot(5000m, 2200m, 4, 600, 12m, 4.8, 12)
            }
            .Zip(s_liftWeightRatios, ApplyLiftWeight).Zip(s_blockRules, ApplyBlockRule).ToArray(),
            Purchases = CreatePurchases(),
            ShopItems = new[]
            {
                Item(ShopItem.LeatherBag, ShopCategory.Equipment, 150m, 1),
                Item(ShopItem.SteelTeeth, ShopCategory.Equipment, 900m, 2),
                Item(ShopItem.WheelShoes, ShopCategory.Equipment, 26000m, 4),
                Item(ShopItem.HoneyRoad, ShopCategory.Map, 4500m, 3),
                Item(ShopItem.SecondHole, ShopCategory.Map, 10000m, 4),
                Item(ShopItem.Slide, ShopCategory.Map, 35000m, 4),
                new ShopItemSpec
                {
                    Item = ShopItem.Bargain, Category = ShopCategory.Rule, FirstCost = 400m, CostGrowth = 8m,
                    MaxCount = 2, StageIndex = 2
                },
                Item(ShopItem.Ledger, ShopCategory.Rule, 150m, 2),
                Item(ShopItem.GoldenOrder, ShopCategory.Rule, 1300m, 2),
                Item(ShopItem.BottomDeal, ShopCategory.Rule, 1700m, 2)
            },
            Tuning = CreateTuning()
        };
    }

    // 다섯 구역을 모두 열어 구역 때문에 막히는 물건이 없는 가게다.
    public static BlackMarket CreateMarket(HeistPriceTable prices, Random random)
    {
        Turf turf = new(prices.Stages);
        turf.Restore(prices.Stages.Count - 1);

        return new BlackMarket(prices.ShopItems, turf, random);
    }

    private static Dictionary<HeistPurchase, PurchaseSpec> CreatePurchases()
    {
        return new Dictionary<HeistPurchase, PurchaseSpec>
        {
            { HeistPurchase.Worker, Purchase(4m, 1.15m, 17, 0) },
            { HeistPurchase.Collector, Purchase(130m, 13m, 3, 1) },
            { HeistPurchase.Soldier, Purchase(1600m, 3m, 4, 2) },
            { HeistPurchase.HoneyPot, Purchase(90m, 3.6m, 2, 1) },
            { HeistPurchase.Winged, Purchase(8000m, 5m, 3, 3) },
            { HeistPurchase.Jaw, Purchase(5m, 14m, 2, 0) },
            { HeistPurchase.Walk, Purchase(7000m, 14m, 2, 3) },
            { HeistPurchase.Mouth, Purchase(1300m, 2m, 2, 2) },
            { HeistPurchase.Crit, Purchase(6m, 6m, 2, 0) },
            { HeistPurchase.HoleWidth, Purchase(150m, 4m, 2, 1) },
            { HeistPurchase.Errand, Purchase(400m, 6m, 4, 3) },
            { HeistPurchase.Boss, Purchase(20000m, 1m, 1, 4) }
        };
    }

    private static HeistTuning CreateTuning()
    {
        return new HeistTuning
        {
            StartingWorkerCount = 2, PlaceIntervalSeconds = 0.15, ErrandRestSeconds = new[] { 8d, 5d, 3d, 1.5d },
            JawSpeedPerLevel = 1.2, WalkSpeedPerLevel = 0.3,
            CritChancePerLevel = 0.075, CritMultiplier = 3, SoldierBiteAmount = 3, SoldierBiteTimeRatio = 0.5,
            WingedWalkTimeRatio = 0.25, HoneyRoadSpeedRatio = 3, HolePerSecond = 1, HoleWidthRate = 1,
            HoneyPotRate = 1.3, SecondHoleRate = 1.5, HoleBacklogLimit = 3,
            CollectorPiecesPerSecondByCount = new[] { 4d, 9d, 60d },
            BargainRatePerCount = 0.25m, BagBiteAmount = 1, SteelTeethBiteAmount = 3,
            WheelShoesWalkTimeRatio = 0.3, SlideWalkRatio = 0.5, SlideRollSeconds = 1.2, TheftsToGold = 2,
            GoldenPriceRatio = 3m, CarriesToEvolve = 7, SugarWalkSpeedRatio = 1.3,
            StickyBiteAmount = 1, MerchantLiftRatio = 3, IronJawBiteTimeRatio = 0.5, LiftStrength = 1,
            SoldierLiftStrength = 4, LiftStrengthPerMouth = 0.8, LiftStartSeconds = 1.2, LiftWalkRatio = 1.5,
            AromaRadius = 3, AromaSpeedRatio = 1.6, HoneyRadius = 3, HoneySeconds = 8, HoneySpeedRatio = 1.5,
            BossDelaySeconds = 1, TributePeriodSeconds = 30, TributeCostRatio = 0.05m, SafeInterestRatio = 0.1m,
            CapoMergeCount = 5, CapoLimit = 5, CapoWorkRatio = 6, CapoNearBiteRatio = 1.25,
            CardFirstPieces = 44, CardPieceGrowth = 2.05, CardSlotCount = 6,
            ChargePeriodSeconds = 12, ChargeSeconds = 3, ChargeSpeedRatio = 2,
            RaidPeriodSeconds = 10, RaidPieceRatio = 0.02, ShotPeriodSeconds = 8, ShotPieceRatio = 0.01,
            TunnelPeriodSeconds = 15, TunnelSeconds = 5, TunnelPerSecond = 1.2, SweepPeriodSeconds = 10,
            DominoPieceRatio = 0.1, FlightSeconds = 0.8, OvertimeSpeedRatio = 1.1, JawsBiteTimeRatio = 0.9,
            CardGoldChance = 0.1, CardGoldMultiplier = 3, ShovelPerSecond = 1, BundleMoneyRatio = 1.15m,
            MightLiftRatio = 1.2, SynergyAntCount = 5, RushExtendSeconds = 0.1, RushLimitSeconds = 6,
            EndlessRushSpeedRatio = 2.5, QuakePieceRatio = 0.06, CrackSeconds = 5, CrackBiteRatio = 2,
            AllOutSeconds = 8, AllOutBiteRatio = 2, PremiumSeconds = 10, PremiumPriceRatio = 2,
            WhistleSeconds = 5, WhistleSpeedRatio = 1.5
        };
    }

    private static StageSpec Stage(decimal expandCost, int ownerStrength, int cells, double walkSeconds)
    {
        return new StageSpec
        {
            ExpandCost = expandCost, OwnerStrength = ownerStrength, Cells = cells, WalkSeconds = walkSeconds
        };
    }

    private static LootSpec Loot(
        decimal openCost, decimal placeCost, int cells, int pieces, decimal price, double biteSeconds, int spots)
    {
        return new LootSpec
        {
            OpenCost = openCost, PlaceCost = placeCost, Cells = cells, Pieces = pieces, PiecePrice = price,
            BiteSeconds = biteSeconds, BiteSpots = spots
        };
    }

    private static LootSpec ApplyLiftWeight(LootSpec loot, double weightRatio)
    {
        loot.LiftWeightRatio = weightRatio;

        return loot;
    }

    private static LootSpec ApplyBlockRule(LootSpec loot, (double PieceWeightRatio, double HoleBlockSeconds) rule)
    {
        loot.PieceWeightRatio = rule.PieceWeightRatio;
        loot.HoleBlockSeconds = rule.HoleBlockSeconds;

        return loot;
    }

    private static PurchaseSpec Purchase(decimal firstCost, decimal growth, int maxCount, int stageIndex)
    {
        return new PurchaseSpec
        {
            FirstCost = firstCost, CostGrowth = growth, MaxCount = maxCount, StageIndex = stageIndex
        };
    }

    private static ShopItemSpec Item(ShopItem item, ShopCategory category, decimal cost, int stageIndex)
    {
        return new ShopItemSpec
        {
            Item = item, Category = category, FirstCost = cost, StageIndex = stageIndex
        };
    }
}
