using System;
using System.Linq;

// 강화나 물건 하나가 바꾸는 수치를 지금 값과 산 뒤 값으로 잰다.
public class EffectMeter
{
    private const double BagBiteCount = 2d;

    private readonly HeistGame _game;
    private readonly HeistPriceTable _prices;
    private readonly ColonyAnt _worker = new(ColonyAntKind.Worker, 0d);
    private readonly ColonyAnt _soldier = new(ColonyAntKind.Soldier, 0d);
    private readonly ColonyAnt _winged = new(ColonyAntKind.Winged, 0d);

    // 시간을 재는 기준으로, 달을 뺀 가장 뒤쪽 장물이다.
    public LootKind Loot => (LootKind)Math.Min((int)_game.UnlockedLoot, (int)LootKind.Car);

    private LootSpec Spec => _prices.Loots[(int)Loot];
    private StageSpec Stage => _prices.Stages[_game.StageIndex];

    public EffectMeter(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
    }

    public (double Now, double Next) Compare(HeistPurchase purchase)
    {
        double now = Measure(purchase);

        // 개미는 살 때 태어나므로 산 횟수로 재지 않는다.
        double next = FindKind(purchase).HasValue
            ? now + 1d
            : _game.Levels.MeasureAfter(purchase, () => Measure(purchase));

        return (now, next);
    }

    public (double Now, double Next) Compare(ShopItem item)
    {
        return (Measure(item), _game.Market.MeasureAfter(item, () => Measure(item)));
    }

    public double Measure(HeistPurchase purchase)
    {
        CrewStats stats = _game.Stats;

        return purchase switch
        {
            HeistPurchase.Worker or HeistPurchase.Soldier or HeistPurchase.Winged =>
                CountAnts(FindKind(purchase).Value),
            HeistPurchase.Jaw => stats.CalculateBiteSeconds(_worker, Spec),
            HeistPurchase.Crit => stats.CritChance,
            HeistPurchase.Mouth => stats.CalculateBiteAmount(_worker),
            HeistPurchase.HoneyPot or HeistPurchase.HoneyPotTraining => stats.CalculateHoleRate(false),
            HeistPurchase.HoleWidth => _game.Levels.GetCappedCount(HeistPurchase.HoleWidth),
            HeistPurchase.SoldierTraining => stats.CalculateBiteAmount(_soldier),
            HeistPurchase.WingedTraining => stats.CalculateBiteAmount(_winged),
            HeistPurchase.Walk => MeasureTripSeconds(),
            HeistPurchase.Collector or HeistPurchase.CollectorTraining => (double)stats.CalculateCollectRate(_game.ReferenceAmount),
            HeistPurchase.Errand => MeasureErrandSeconds(),
            HeistPurchase.Boss => stats.CalculateLiftStrength(_worker),
            _ => throw new ArgumentOutOfRangeException(nameof(purchase))
        };
    }

    private static ColonyAntKind? FindKind(HeistPurchase purchase)
    {
        return purchase switch
        {
            HeistPurchase.Worker => ColonyAntKind.Worker,
            HeistPurchase.Soldier => ColonyAntKind.Soldier,
            HeistPurchase.Winged => ColonyAntKind.Winged,
            _ => null
        };
    }

    // 간부로 합친 개미는 산 횟수에 남아 있으므로 살아 있는 수를 센다.
    private int CountAnts(ColonyAntKind kind) => _game.Ants.Count(ant => ant.Kind == kind && !ant.IsCapo);

    private double Measure(ShopItem item)
    {
        CrewStats stats = _game.Stats;

        return item switch
        {
            ShopItem.LeatherBag => stats.HasBag ? BagBiteCount : 1d,
            ShopItem.SteelTeeth => stats.CalculateTeethPace(Spec.BiteSpots),
            ShopItem.WheelShoes => stats.CalculateReturnSeconds(_worker, Stage),
            ShopItem.HoneyRoad => stats.CalculateRoadPace(_game.Ants.Count),
            ShopItem.SecondHole => stats.UsesSecondHole(LootKind.Watermelon) ? _prices.Tuning.SecondHoleWalkRatio : 1d,
            ShopItem.Slide => stats.CalculateLiftSeconds(Stage, Spec),
            _ => _game.Market.GetCount(item)
        };
    }

    // 빈 입으로 갔다가 조각을 물고 돌아오는 시간이다.
    private double MeasureTripSeconds()
    {
        return _game.Stats.CalculateReturnSeconds(_worker, Stage)
            + _game.Stats.CalculateCarrySeconds(_worker, Stage, Spec);
    }

    // 아직 사지 않았으면 0이다.
    private double MeasureErrandSeconds()
    {
        int level = _game.Levels.GetCount(HeistPurchase.Errand);

        return level == 0 ? 0d : _game.Stats.CalculateErrandRestSeconds(level);
    }
}
