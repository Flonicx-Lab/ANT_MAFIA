using System;

// 산 강화, 암시장 물건, 진화로 개미와 구멍의 수치를 계산한다.
public class CrewStats
{
    private readonly HeistTuning _tuning;
    private readonly CrewLevels _levels;
    private readonly BlackMarket _market;
    private readonly Random _random;

    public CardLoadout Cards { get; }

    public CrewStats(HeistTuning tuning, CrewLevels levels, BlackMarket market, Random random,
        CardLoadout cards = null)
    {
        Cards = cards ?? new CardLoadout(new CardTuning());
        _tuning = tuning;
        _levels = levels;
        _market = market;
        _random = random;
    }

    public double CalculateWalkSeconds(ColonyAnt ant, StageSpec stage)
    {
        double seconds = stage.WalkSeconds / CalculateWalkSpeed();

        if (ant.Evolution == AntEvolution.Sugar)
        {
            seconds /= _tuning.SugarWalkSpeedRatio;
        }

        return ant.Kind == ColonyAntKind.Winged ? seconds * _tuning.WingedWalkTimeRatio : seconds;
    }

    public double CalculateCarrySeconds(ColonyAnt ant, StageSpec stage, LootSpec loot)
    {
        return CalculateWalkSeconds(ant, stage) * loot.PieceWeightRatio;
    }

    public double CalculateBiteSeconds(ColonyAnt ant, LootSpec loot)
    {
        double seconds = loot.BiteSeconds / (1d + (_tuning.JawSpeedPerLevel * _levels.GetCount(HeistPurchase.Jaw)));

        if (ant.Kind == ColonyAntKind.Soldier)
        {
            seconds *= _tuning.SoldierBiteTimeRatio;
        }

        seconds *= Cards.BiteTimeRatio;

        return ant.Evolution == AntEvolution.IronJaw ? seconds * _tuning.IronJawBiteTimeRatio : seconds;
    }

    // 급소 물기를 추첨하므로 깨물기가 끝날 때 한 번만 부른다.
    public int RollBiteAmount(ColonyAnt ant)
    {
        int amount = 1 + _levels.GetCount(HeistPurchase.Mouth);

        if (ant.Kind == ColonyAntKind.Soldier)
        {
            amount *= _tuning.SoldierBiteAmount;
        }

        if (ant.Evolution == AntEvolution.Sticky)
        {
            amount += _tuning.StickyBiteAmount;
        }

        if (_market.HasEquipment(ant.Kind, ShopItem.LeatherBag))
        {
            amount += _tuning.BagBiteAmount;
        }

        double critChance = _tuning.CritChancePerLevel * _levels.GetCount(HeistPurchase.Crit);

        return _random.NextDouble() < critChance ? amount * _tuning.CritMultiplier : amount;
    }

    // 흥정은 입에 물고 나른 조각에만 붙는다. 통째로 든 값에는 쓰지 않는다.
    public decimal CalculateCargoAmount(int pieces, LootSpec loot)
    {
        decimal bargainRate = _tuning.BargainRatePerCount * _market.GetCount(ShopItem.Bargain);

        return CalculatePieceAmount(pieces, loot) + (pieces * loot.PiecePrice * bargainRate);
    }

    // 황금 조각 카드는 조각마다 추첨하므로 값이 정해질 때 한 번만 부른다.
    public decimal CalculatePieceAmount(int pieces, LootSpec loot)
    {
        int paidPieces = pieces;

        for (int i = 0; Cards.Has(CardKind.GoldPiece) && i < pieces; i++)
        {
            paidPieces += _random.NextDouble() < Cards.Tuning.GoldChance ? Cards.Tuning.GoldMultiplier - 1 : 0;
        }

        return paidPieces * loot.PiecePrice;
    }

    public double CalculateLiftStrength(ColonyAnt ant)
    {
        double strength = ant.Kind == ColonyAntKind.Soldier ? _tuning.SoldierLiftStrength : 1d;
        strength *= 1d + (_tuning.LiftStrengthPerMouth * _levels.GetCount(HeistPurchase.Mouth));
        strength *= _tuning.LiftStrength * Cards.LiftStrengthRatio;

        return ant.Evolution == AntEvolution.Merchant ? strength * _tuning.MerchantLiftRatio : strength;
    }

    public double CalculateLiftSeconds(StageSpec stage, LootSpec loot)
    {
        double walkSeconds = stage.WalkSeconds * _tuning.LiftWalkRatio * loot.LiftWeightRatio;

        return _tuning.LiftStartSeconds + (walkSeconds / CalculateWalkSpeed());
    }

    // 막힌 동안에는 첫 구멍을 뺀 꿀단지개미와 두 번째 구멍만 받는다.
    public double CalculateHoleRate(bool isBlocked)
    {
        double cardRate = isBlocked ? 0d : Cards.HoleBonusPerSecond;

        return (_tuning.HolePerSecond * CalculateHoleRatio(isBlocked)) + cardRate;
    }

    // 구멍이 받는 짐 가운데 꿀단지개미 덕에 더 받는 비율이다.
    public double CalculateHoneyPotShare(bool isBlocked)
    {
        double ratio = CalculateHoleRatio(isBlocked);

        return ratio > 0d ? CalculateHoneyPotWidening() / ratio : 0d;
    }

    // 수금개미가 모두 1초에 줍는 값이다.
    public decimal CalculateCollectRate(decimal referenceAmount)
    {
        return _tuning.CollectorPiecesPerSecond * _levels.GetCount(HeistPurchase.Collector) * referenceAmount;
    }

    private double CalculateHoneyPotWidening()
    {
        return _tuning.HoneyPotRate * _levels.GetCount(HeistPurchase.HoneyPot);
    }

    private double CalculateHoleRatio(bool isBlocked)
    {
        double firstHoleRatio = 1d + (_tuning.HoleWidthRate * _levels.GetCount(HeistPurchase.HoleWidth));
        double helperRatio = CalculateHoneyPotWidening()
            + (_tuning.SecondHoleRate * _market.GetCount(ShopItem.SecondHole));

        return isBlocked ? helperRatio : firstHoleRatio + helperRatio;
    }

    private double CalculateWalkSpeed()
    {
        double speed = 1d + (_tuning.WalkSpeedPerLevel * _levels.GetCount(HeistPurchase.Walk));
        speed *= Cards.WalkSpeedRatio;

        return _market.GetCount(ShopItem.HoneyRoad) > 0 ? speed * _tuning.HoneyRoadSpeedRatio : speed;
    }
}
