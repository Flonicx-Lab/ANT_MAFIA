using System;

// 산 강화, 암시장 물건, 진화, 계급으로 개미와 구멍의 수치를 계산한다.
public class CrewStats
{
    // 부두목이 지휘하면 함께 드는 힘에 곱한다.
    public const double BossLiftRatio = 1.5d;

    private readonly HeistTuning _tuning;
    private readonly CrewLevels _levels;
    private readonly BlackMarket _market;
    private readonly Random _random;

    public CardLoadout Cards { get; }
    public double CritChance => _tuning.CritChancePerLevel * _levels.GetCount(HeistPurchase.Crit);

    public CrewStats(HeistPriceTable prices, CrewLevels levels, BlackMarket market, Random random,
        CardLoadout cards = null)
    {
        Cards = cards ?? new CardLoadout(prices.Tuning);
        _tuning = prices.Tuning;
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

    // 빈 입으로 장물에 돌아가는 시간이다. 바퀴 신발은 여기에만 든다.
    public double CalculateReturnSeconds(ColonyAnt ant, StageSpec stage)
    {
        double seconds = CalculateWalkSeconds(ant, stage);

        return _market.GetCount(ShopItem.WheelShoes) > 0
            ? seconds * _tuning.WheelShoesWalkTimeRatio
            : seconds;
    }

    public double CalculateCarrySeconds(ColonyAnt ant, StageSpec stage, LootSpec loot)
    {
        return CalculateWalkSeconds(ant, stage) * loot.PieceWeightRatio;
    }

    public double CalculateBiteSeconds(ColonyAnt ant, LootSpec loot)
    {
        double seconds = loot.BiteSeconds / CalculateLevelSpeed(_tuning.JawSpeedPerLevel, HeistPurchase.Jaw);

        if (ant.Kind == ColonyAntKind.Soldier)
        {
            seconds *= _tuning.SoldierBiteTimeRatio;
        }

        seconds *= Cards.BiteTimeRatio;

        return ant.Evolution == AntEvolution.IronJaw ? seconds * _tuning.IronJawBiteTimeRatio : seconds;
    }

    // 깨무는 시간이 평소의 몇 배로 흐르는지다.
    public double CalculateBitePace(ColonyAnt ant)
    {
        double commandPace = ant.Squad is { IsCommanded: true } ? _tuning.CommandBiteRatio : 1d;

        return Cards.BitePace * commandPace * ant.WorkPace * CalculateTeethPace(ant.Target.BiterCount)
            * CalculateSquadPace(ant);
    }

    // 조원은 간부의 지휘를 받아 뜯고 걷는 일이 모두 빠르다.
    public double CalculateSquadPace(ColonyAnt ant)
    {
        return ant.Squad != null && !ant.IsCapo ? _tuning.CapoCrewPaceRatio : 1d;
    }

    // 강철 이빨은 여럿이 한 장물에 붙을수록 빨라진다.
    public double CalculateTeethPace(int biterCount)
    {
        if (_market.GetCount(ShopItem.SteelTeeth) == 0)
        {
            return 1d;
        }

        return Math.Min(_tuning.TeethPaceLimit, 1d + (_tuning.TeethPacePerBiter * Math.Max(0, biterCount - 1)));
    }

    // 꿀길은 함께 걷는 개미가 많을수록 빨라진다. 나는 개미는 밟지 않는다.
    public double CalculateRoadPace(int walkerCount)
    {
        return _market.GetCount(ShopItem.HoneyRoad) == 0
            ? 1d
            : Math.Min(_tuning.HoneyRoadPaceLimit, 1d + (_tuning.HoneyRoadPacePerAnt * walkerCount));
    }

    // 급소를 물지 않았을 때 한 번에 뜯는 조각 수다.
    public int CalculateBiteAmount(ColonyAnt ant)
    {
        int amount = 1 + _levels.GetCappedCount(HeistPurchase.Mouth);

        if (ant.Kind == ColonyAntKind.Soldier)
        {
            amount *= _tuning.SoldierBiteAmount
                + (_tuning.SoldierBitePerTraining * _levels.GetCappedCount(HeistPurchase.SoldierTraining));
        }

        if (ant.Kind == ColonyAntKind.Winged)
        {
            amount *= 1 + (_tuning.WingedBitePerTraining * _levels.GetCappedCount(HeistPurchase.WingedTraining));
        }

        if (ant.Evolution == AntEvolution.Sticky)
        {
            amount += _tuning.StickyBiteAmount;
        }

        return amount;
    }

    // 급소 물기를 추첨하므로 깨물기가 끝날 때 한 번만 부른다.
    public int RollBiteAmount(ColonyAnt ant, out bool isCritical)
    {
        int amount = CalculateBiteAmount(ant);
        isCritical = _random.NextDouble() < CritChance;

        return isCritical ? amount * _tuning.CritMultiplier : amount;
    }

    // 가죽 배낭을 메면 한 입을 등에 싣고 한 입을 더 문 뒤에 나른다.
    public bool HasBag => _market.GetCount(ShopItem.LeatherBag) > 0;

    public bool HasSecondHole => _market.GetCount(ShopItem.SecondHole) > 0;

    // 정원부터 바깥의 장물은 두 번째 구멍이 더 가깝다.
    public bool UsesSecondHole(LootKind kind)
    {
        return HasSecondHole && SideLoot.GetHome(kind) >= LootKind.Watermelon;
    }

    // 총공격에 보태는 힘이다.
    public int CalculateFightStrength(ColonyAnt ant)
    {
        bool isTrained = ant.Kind == ColonyAntKind.Soldier;
        int training = isTrained ? _levels.GetCappedCount(HeistPurchase.SoldierTraining) : 0;

        return ant.FightStrength + (_tuning.SoldierFightPerTraining * training);
    }

    // 구멍을 넓힌 만큼 뒤 구역의 장물까지 통째로 들어간다. 첫 구역의 것은 처음부터 들어간다.
    public bool FitsHole(LootKind kind)
    {
        return _levels.GetCappedCount(HeistPurchase.HoleWidth) >= (int)SideLoot.GetHome(kind);
    }

    public decimal CalculatePiecePrice(Loot loot, LootSpec spec)
    {
        return loot.IsGolden ? spec.PiecePrice * _tuning.GoldenPriceRatio : spec.PiecePrice;
    }

    // 흥정은 입에 물고 나른 조각에만 붙는다. 통째로 든 값에는 쓰지 않는다. 황금 조각이 섞였으면 isGolden이 참이다.
    public decimal CalculateCargoAmount(int pieces, Loot loot, LootSpec spec, out bool isGolden)
    {
        decimal bargainRate = _tuning.BargainRatePerCount * _market.GetCappedCount(ShopItem.Bargain);

        decimal plainAmount = pieces * CalculatePiecePrice(loot, spec);
        decimal pieceAmount = CalculatePieceAmount(pieces, loot, spec);
        isGolden = pieceAmount > plainAmount;

        return pieceAmount + (plainAmount * bargainRate);
    }

    // 황금 조각 카드는 조각마다 추첨하므로 값이 정해질 때 한 번만 부른다. 황금 장물에는 겹치지 않는다.
    public decimal CalculatePieceAmount(int pieces, Loot loot, LootSpec spec)
    {
        int paidPieces = pieces;

        for (int i = 0; !loot.IsGolden && Cards.Has(CardKind.GoldPiece) && i < pieces; i++)
        {
            paidPieces += _random.NextDouble() < _tuning.CardGoldChance ? _tuning.CardGoldMultiplier - 1 : 0;
        }

        return paidPieces * CalculatePiecePrice(loot, spec);
    }

    public double CalculateLiftStrength(ColonyAnt ant)
    {
        double strength = ant.Kind == ColonyAntKind.Soldier ? _tuning.SoldierLiftStrength : 1d;
        strength *= 1d + (_tuning.LiftStrengthPerMouth * _levels.GetCappedCount(HeistPurchase.Mouth));
        strength *= _tuning.LiftStrength * Cards.LiftStrengthRatio;
        strength *= ant.IsCapo ? ant.Squad.CalculateCapoShare(_tuning.CapoWorkRatio) : 1d;
        strength *= _levels.GetCount(HeistPurchase.Boss) > 0 ? BossLiftRatio : 1d;

        return ant.Evolution == AntEvolution.Merchant ? strength * _tuning.MerchantLiftRatio : strength;
    }

    public double CalculateLiftSeconds(StageSpec stage, LootSpec loot)
    {
        double walkSeconds = stage.WalkSeconds * _tuning.LiftWalkRatio * loot.LiftWeightRatio;
        walkSeconds *= _market.GetCount(ShopItem.Slide) > 0 ? _tuning.SlideLiftRatio : 1d;

        return _tuning.LiftStartSeconds + (walkSeconds / CalculateWalkSpeed());
    }

    // 저장된 단계가 가격표보다 높으면 마지막 단계로 본다.
    public double CalculateErrandRestSeconds(int level)
    {
        double[] seconds = _tuning.ErrandRestSeconds;

        return seconds[Math.Min(level, seconds.Length) - 1];
    }

    // 막힌 동안에는 꿀단지개미만 받는다.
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

    // 수금개미가 모두 1초에 줍는 값이다. 장물이 비싸지고 개미가 늘어도 요즘 떨어지는 돈에는 뒤처지지 않는다.
    public decimal CalculateCollectRate(decimal referenceAmount, decimal incomePerSecond)
    {
        int count = _levels.GetCappedCount(HeistPurchase.Collector);

        if (count == 0)
        {
            return 0m;
        }

        int trainings = _levels.GetCappedCount(HeistPurchase.CollectorTraining);
        decimal amount = (decimal)_tuning.CollectorPiecesPerSecondByCount[count - 1] * referenceAmount
            * (1m + (_tuning.CollectorRatePerTraining * trainings));
        decimal keepUpRatio = _tuning.CollectorKeepUpRatio
            + (_tuning.CollectorKeepUpPerLevel * (count - 1 + trainings));

        return Math.Max(amount, incomePerSecond * keepUpRatio);
    }

    private double CalculateHoneyPotWidening()
    {
        double training = _tuning.HoneyPotRatePerTraining * _levels.GetCappedCount(HeistPurchase.HoneyPotTraining);

        return _tuning.HoneyPotRate * _levels.GetCount(HeistPurchase.HoneyPot) * (1d + training);
    }

    private double CalculateHoleRatio(bool isBlocked)
    {
        return (isBlocked ? 0d : 1d) + CalculateHoneyPotWidening();
    }

    // 단계마다 같은 배수로 빨라져, 뒤 단계를 사도 처음만큼 티가 난다.
    private double CalculateLevelSpeed(double speedPerLevel, HeistPurchase purchase)
    {
        return Math.Pow(1d + speedPerLevel, _levels.GetCappedCount(purchase));
    }

    private double CalculateWalkSpeed()
    {
        double speed = CalculateLevelSpeed(_tuning.WalkSpeedPerLevel, HeistPurchase.Walk);

        return speed * Cards.WalkSpeedRatio;
    }
}
