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
                Stage(0m, 0, 10, 1), Stage(25m, 5, 20, 1.6), Stage(320m, 15, 32, 2),
                Stage(3000m, 30, 48, 7.8), Stage(45000m, 60, 64, 3)
            },
            Loots = new[]
            {
                Loot(0m, 1m, 1, 12, 1m, 4.6, 3), Loot(22m, 12m, 2, 60, 2m, 3, 6),
                Loot(300m, 270m, 4, 400, 6.5m, 12, 10), Loot(1600m, 1300m, 8, 1200, 15m, 9.7, 16),
                Loot(220000m, 0m, 16, 54000, 20m, 3, 30),
                Loot(8m, 5m, 1, 24, 1m, 2.0, 3), Loot(60m, 60m, 2, 60, 4m, 1.0, 1),
                Loot(500m, 350m, 3, 240, 7m, 3.0, 8), Loot(5000m, 2200m, 4, 600, 12m, 4.8, 12)
            }
            .Zip(s_liftWeightRatios, ApplyLiftWeight).Zip(s_blockRules, ApplyBlockRule).ToArray(),
            Purchases = CreatePurchases(),
            ShopItems = new[]
            {
                Item(ShopItem.LeatherBag, ShopCategory.Equipment, 70m, 1),
                Item(ShopItem.SteelTeeth, ShopCategory.Equipment, 1100m, 2),
                Item(ShopItem.WheelShoes, ShopCategory.Equipment, 12000m, 3),
                Item(ShopItem.SecondHole, ShopCategory.Map, 1500m, 2),
                Item(ShopItem.HoneyRoad, ShopCategory.Map, 17000m, 3),
                Item(ShopItem.Slide, ShopCategory.Map, 18000m, 3),
                new ShopItemSpec
                {
                    Item = ShopItem.Bargain, Category = ShopCategory.Rule, FirstCost = 800m, CostGrowth = 6m,
                    MaxCount = 2, StageIndex = 2
                },
                Item(ShopItem.Ledger, ShopCategory.Rule, 80m, 1),
                Item(ShopItem.GoldenOrder, ShopCategory.Rule, 1000m, 2),
                Item(ShopItem.BottomDeal, ShopCategory.Rule, 14000m, 3)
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
            { HeistPurchase.Worker, Purchase(4m, 1.25m, 21, 0, 7) },
            { HeistPurchase.Collector, Purchase(70m, 10.5m, 4, 1, 1) },
            { HeistPurchase.Soldier, Purchase(900m, 2.4m, 4, 2, 2) },
            { HeistPurchase.HoneyPot, Purchase(220m, 20m, 3, 2, 1) },
            { HeistPurchase.Winged, Purchase(9000m, 1.8m, 3, 3, 2) },
            { HeistPurchase.Jaw, Purchase(5m, 7.6m, 5, 0, 1) },
            { HeistPurchase.Walk, Purchase(30m, 3.5m, 5, 1, 2) },
            { HeistPurchase.Mouth, Purchase(400m, 2.8m, 5, 2, 2) },
            { HeistPurchase.Crit, Purchase(6m, 7.4m, 5, 0, 1) },
            { HeistPurchase.HoleWidth, Purchase(90m, 8m, 4, 1, 1) },
            { HeistPurchase.Errand, Purchase(400m, 6m, 4, 0, 4) },
            { HeistPurchase.Boss, Purchase(45000m, 1m, 1, 0, 1) },
            { HeistPurchase.SoldierTraining, Purchase(500m, 4.5m, 3, 2, 1) },
            { HeistPurchase.WingedTraining, Purchase(2500m, 2.4m, 3, 3, 2) },
            { HeistPurchase.CollectorTraining, Purchase(600m, 5.5m, 3, 2, 1) },
            { HeistPurchase.HoneyPotTraining, Purchase(400m, 5.5m, 3, 2, 1) }
        };
    }

    private static HeistTuning CreateTuning()
    {
        return new HeistTuning
        {
            StartingWorkerCount = 2, PlaceIntervalSeconds = 0.15, ErrandRestSeconds = new[] { 8d, 5d, 3d, 1.5d },
            JawSpeedPerLevel = 0.5, WalkSpeedPerLevel = 0.2,
            CritChancePerLevel = 0.1, CritMultiplier = 3, SoldierBiteAmount = 3, SoldierBiteTimeRatio = 0.5,
            WingedWalkTimeRatio = 0.25, HoneyRoadPacePerAnt = 0.1, HoneyRoadPaceLimit = 2.5,
            HolePerSecond = 1.3, HoneyPotRate = 1.5, SecondHoleWalkRatio = 0.5, HoleBacklogLimit = 3,
            CollectorPiecesPerSecondByCount = new[] { 4d, 12d, 28d, 80d },
            BargainRatePerCount = 0.25m, TeethPacePerBiter = 0.08, TeethPaceLimit = 2,
            WheelShoesWalkTimeRatio = 0.3, SlideLiftRatio = 0.35,
            SoldierBitePerTraining = 1, SoldierFightPerTraining = 3, WingedBitePerTraining = 1,
            CollectorRatePerTraining = 0.8m, HoneyPotRatePerTraining = 0.5, TheftsToGold = 2,
            GoldenPriceRatio = 3m, CarriesToEvolve = 7, SugarWalkSpeedRatio = 1.3,
            StickyBiteAmount = 1, MerchantLiftRatio = 3, IronJawBiteTimeRatio = 0.5, LiftStrength = 1,
            SoldierLiftStrength = 4, LiftStrengthPerMouth = 0.35, LiftStartSeconds = 1.2, LiftWalkRatio = 1.5,
            AromaRadius = 3, AromaSpeedRatio = 1.6, HoneyRadius = 3, HoneySeconds = 8, HoneySpeedRatio = 1.5,
            BossDelaySeconds = 1, TributePeriodSeconds = 30, TributeCostRatio = 0.05m, SafeInterestRatio = 0.1m,
            CapoMergeCount = 5, CapoLimit = 5, CapoWorkRatio = 6,
            CapoFirstCost = 30m, CapoCostGrowth = 5m, CapoCrewPaceRatio = 1.5,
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

    private static PurchaseSpec Purchase(
        decimal firstCost, decimal growth, int maxCount, int stageIndex, int countPerStage)
    {
        return new PurchaseSpec
        {
            FirstCost = firstCost, CostGrowth = growth, MaxCount = maxCount, StageIndex = stageIndex,
            CountPerStage = countPerStage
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
