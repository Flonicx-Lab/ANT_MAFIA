using System.Collections.Generic;
using System.Linq;

// 확정 스펙의 값으로 채운 시험용 가격표를 만든다.
public static class HeistTestPrices
{
    private static readonly double[] s_liftWeightRatios = { 1, 1.1, 1.25, 1.5, 2, 1, 1.3, 1.25, 1 };

    private static readonly (double PieceWeightRatio, double HoleBlockSeconds)[] s_blockRules =
    {
        (1, 0.2), (1.15, 0.4), (1.35, 1), (1.6, 2), (1.8, 0),
        (1, 0.2), (1, 0.6), (1.2, 0.8), (1, 0)
    };

    public static HeistPriceTable Create()
    {
        return new HeistPriceTable
        {
            Stages = new[]
            {
                Stage(0m, 0, 10, 1.4), Stage(20m, 2, 20, 1.8), Stage(600m, 5, 32, 2.2),
                Stage(8000m, 8, 48, 2.6), Stage(60000m, 12, 64, 3.0)
            },
            Loots = new[]
            {
                Loot(0m, 1m, 1, 12, 1m, 2.0, 3), Loot(22m, 12m, 2, 60, 2m, 2.4, 6),
                Loot(290m, 200m, 4, 400, 6m, 3.2, 10), Loot(3000m, 2000m, 8, 1200, 18m, 4.8, 16),
                Loot(10000m, 0m, 16, 8000, 30m, 7.0, 30),
                Loot(8m, 5m, 1, 24, 1m, 2.0, 3), Loot(60m, 40m, 2, 60, 4m, 1.0, 1),
                Loot(500m, 250m, 3, 240, 7m, 3.0, 8), Loot(5000m, 1500m, 4, 600, 12m, 4.8, 12)
            }
            .Zip(s_liftWeightRatios, ApplyLiftWeight).Zip(s_blockRules, ApplyBlockRule).ToArray(),
            Purchases = CreatePurchases(),
            ShopItems = new[]
            {
                Item(ShopItem.LeatherBag, ShopCategory.Equipment, 150m),
                Item(ShopItem.SteelTeeth, ShopCategory.Equipment, 1200m),
                Item(ShopItem.WheelShoes, ShopCategory.Equipment, 4000m),
                Item(ShopItem.HoneyRoad, ShopCategory.Map, 1500m),
                Item(ShopItem.SecondHole, ShopCategory.Map, 5000m),
                Item(ShopItem.Slide, ShopCategory.Map, 12000m),
                new ShopItemSpec
                {
                    Item = ShopItem.Bargain, Category = ShopCategory.Rule, FirstCost = 500m, CostGrowth = 2.7m,
                    MaxCount = 5
                },
                Item(ShopItem.Ledger, ShopCategory.Rule, 200m),
                Item(ShopItem.GoldenOrder, ShopCategory.Rule, 2000m),
                Item(ShopItem.BottomDeal, ShopCategory.Rule, 5000m)
            },
            Tuning = CreateTuning()
        };
    }

    private static Dictionary<HeistPurchase, PurchaseSpec> CreatePurchases()
    {
        return new Dictionary<HeistPurchase, PurchaseSpec>
        {
            { HeistPurchase.Worker, Purchase(4m, 1.2m, 28, 0) },
            { HeistPurchase.Collector, Purchase(130m, 2.5m, 5, 1) },
            { HeistPurchase.Soldier, Purchase(300m, 1.25m, 10, 2) },
            { HeistPurchase.HoneyPot, Purchase(300m, 1.6m, 5, 2) },
            { HeistPurchase.Winged, Purchase(2000m, 1.3m, 8, 3) },
            { HeistPurchase.Jaw, Purchase(25m, 1.8m, 8, 0) },
            { HeistPurchase.Walk, Purchase(35m, 2m, 6, 0) },
            { HeistPurchase.Mouth, Purchase(90m, 3m, 5, 0) },
            { HeistPurchase.Crit, Purchase(80m, 2m, 5, 1) },
            { HeistPurchase.HoleWidth, Purchase(30m, 3.2m, 6, 0) },
            { HeistPurchase.Errand, Purchase(600m, 1m, 1, 2) },
            { HeistPurchase.Boss, Purchase(6000m, 1m, 1, 3) }
        };
    }

    private static HeistTuning CreateTuning()
    {
        return new HeistTuning
        {
            StartingWorkerCount = 2, PlaceIntervalSeconds = 0.15, JawSpeedPerLevel = 0.25, WalkSpeedPerLevel = 0.2,
            CritChancePerLevel = 0.05, CritMultiplier = 3, SoldierBiteAmount = 4, SoldierBiteTimeRatio = 1.6,
            WingedWalkTimeRatio = 0.4, HoneyRoadSpeedRatio = 1.25, HolePerSecond = 1.3, HoleWidthRate = 0.7,
            HoneyPotRate = 0.6, SecondHoleRate = 1.5, HoleBacklogLimit = 3, CollectorPiecesPerSecond = 4.8m,
            BargainRatePerCount = 0.1m, BagBiteAmount = 1, SteelTeethBiteAmount = 1,
            WheelShoesWalkTimeRatio = 0.5, SlideWalkRatio = 0.5, SlideRollSeconds = 1.2, TheftsToGold = 3,
            GoldenPriceRatio = 3m, CarriesToEvolve = 5, SugarWalkSpeedRatio = 1.3,
            StickyBiteAmount = 1, MerchantLiftRatio = 3, IronJawBiteTimeRatio = 0.5, LiftStrength = 2,
            SoldierLiftStrength = 4, LiftStrengthPerMouth = 0.5, LiftStartSeconds = 1.2, LiftWalkRatio = 1.5,
            AromaRadius = 3, AromaSpeedRatio = 1.6, HoneyRadius = 3, HoneySeconds = 8, HoneySpeedRatio = 1.5,
            BossDelaySeconds = 0.2, TributePeriodSeconds = 30, TributeCostRatio = 0.05m, SafeInterestRatio = 0.1m,
            CapoMergeCount = 5, CapoLimit = 5, CapoWorkRatio = 6, CapoNearBiteRatio = 1.25,
            CardFirstPieces = 44, CardPieceGrowth = 2.05, CardSlotCount = 6,
            ChargePeriodSeconds = 12, ChargeSeconds = 3, ChargeSpeedRatio = 2,
            RaidPeriodSeconds = 10, RaidPieceRatio = 0.05, ShotPeriodSeconds = 8, ShotPieceRatio = 0.03,
            TunnelPeriodSeconds = 15, TunnelSeconds = 5, TunnelPerSecond = 1.2, SweepPeriodSeconds = 10,
            DominoPieceRatio = 0.25, FlightSeconds = 0.8, OvertimeSpeedRatio = 1.1, JawsBiteTimeRatio = 0.9,
            CardGoldChance = 0.1, CardGoldMultiplier = 3, ShovelPerSecond = 1, BundleMoneyRatio = 1.15m,
            MightLiftRatio = 1.2, SynergyAntCount = 5, RushExtendSeconds = 0.1, RushLimitSeconds = 6,
            EndlessRushSpeedRatio = 2.5, QuakePieceRatio = 0.15, CrackSeconds = 5, CrackBiteRatio = 2,
            AllOutSeconds = 8, AllOutBiteRatio = 2, PremiumSeconds = 10, PremiumPriceRatio = 2,
            WhistleSeconds = 5, WhistleSpeedRatio = 1.5
        };
    }

    private static StageSpec Stage(decimal expandCost, int seizeAntCount, int cells, double walkSeconds)
    {
        return new StageSpec
        {
            ExpandCost = expandCost, SeizeAntCount = seizeAntCount, Cells = cells, WalkSeconds = walkSeconds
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

    private static ShopItemSpec Item(ShopItem item, ShopCategory category, decimal cost)
    {
        return new ShopItemSpec { Item = item, Category = category, FirstCost = cost };
    }
}
