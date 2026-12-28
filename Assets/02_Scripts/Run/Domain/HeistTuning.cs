// 개미의 속도, 힘, 구멍처럼 가격이 아닌 계산 값이다.
public class HeistTuning
{
    public int StartingWorkerCount { get; set; }
    public double PlaceIntervalSeconds { get; set; }

    // 심부름꾼이 하나 놓고 쉬는 시간이다. 단계 순서다.
    public double[] ErrandRestSeconds { get; set; }
    public double JawSpeedPerLevel { get; set; }
    public double WalkSpeedPerLevel { get; set; }
    public double CritChancePerLevel { get; set; }
    public int CritMultiplier { get; set; }
    public int SoldierBiteAmount { get; set; }
    public double SoldierBiteTimeRatio { get; set; }
    public double WingedWalkTimeRatio { get; set; }

    // 꿀길은 함께 걷는 개미 한 마리마다 이만큼 빨라지고, 한계 배수에서 멈춘다.
    public double HoneyRoadPacePerAnt { get; set; }
    public double HoneyRoadPaceLimit { get; set; }
    public double HolePerSecond { get; set; }
    public double HoneyPotRate { get; set; }

    // 먼 장물과 두 번째 구멍 사이를 걷는 시간의 비율이다. 첫 구멍까지 걷는 시간이 1이다.
    public double SecondHoleWalkRatio { get; set; }
    public int HoleBacklogLimit { get; set; }

    // 수금개미들이 함께 1초에 줍는 조각 수다. 마릿수 순서다. 뒤 구역일수록 돈이 빨리 쌓여 고르게 늘리지 않는다.
    public double[] CollectorPiecesPerSecondByCount { get; set; }
    public decimal BargainRatePerCount { get; set; }

    // 강철 이빨을 끼면 한 장물에 함께 붙은 개미 한 마리마다 이만큼 빨리 뜯고, 한계 배수에서 멈춘다.
    public double TeethPacePerBiter { get; set; }
    public double TeethPaceLimit { get; set; }

    // 바퀴 신발을 찬 개미가 빈 입으로 걷는 시간에 곱한다.
    public double WheelShoesWalkTimeRatio { get; set; }

    // 미끄럼틀이 있을 때 장물을 통째로 옮기는 시간에 곱한다.
    public double SlideLiftRatio { get; set; }
    public int TheftsToGold { get; set; }
    public decimal GoldenPriceRatio { get; set; }
    public int CarriesToEvolve { get; set; }
    public double SugarWalkSpeedRatio { get; set; }
    public int StickyBiteAmount { get; set; }
    public double MerchantLiftRatio { get; set; }
    public double IronJawBiteTimeRatio { get; set; }
    public double LiftStrength { get; set; }
    public double SoldierLiftStrength { get; set; }
    public double LiftStrengthPerMouth { get; set; }
    public double LiftStartSeconds { get; set; }
    public double LiftWalkRatio { get; set; }
    public double BossDelaySeconds { get; set; }

    // 치즈 냄새가 닿는 거리와, 냄새를 따라가는 빈 입 개미의 걸음에 곱하는 값이다.
    public double AromaRadius { get; set; }
    public double AromaSpeedRatio { get; set; }

    // 꿀이 닿는 거리와 마르는 시간, 꿀을 밟은 개미의 걸음에 곱하는 값이다.
    public double HoneyRadius { get; set; }
    public double HoneySeconds { get; set; }
    public double HoneySpeedRatio { get; set; }

    // 아래는 훈련 한 번마다 더해지는 값이다. 비율은 처음 힘에 대한 것이다.
    public int SoldierBitePerTraining { get; set; }
    public int SoldierFightPerTraining { get; set; }
    public int WingedBitePerTraining { get; set; }
    public decimal CollectorRatePerTraining { get; set; }

    // 수금개미가 요즘 1초에 떨어지는 돈의 몇 배까지는 늘 줍는지다. 한 마리의 값과, 한 마리나 훈련 하나를 더할 때 느는 값이다.
    public decimal CollectorKeepUpRatio { get; set; } = 1.2m;
    public decimal CollectorKeepUpPerLevel { get; set; } = 0.15m;
    public double HoneyPotRatePerTraining { get; set; }

    public double TributePeriodSeconds { get; set; }

    // 구역마다 차지한 값의 이만큼을 한 번에 바친다.
    public decimal TributeCostRatio { get; set; }

    // 상납이 들어올 때마다 금고에 남아 있던 상납금에 붙는다.
    public decimal SafeInterestRatio { get; set; }

    // 간부까지 더한 한 조의 일개미 수다. 서버의 칸 이름은 합치던 때 그대로다.
    public int CapoMergeCount { get; set; }
    public int CapoLimit { get; set; }

    // 한 조가 함께 드는 힘이다. 일개미 한 마리가 1이다.
    public int CapoWorkRatio { get; set; }

    // 아래 셋은 서버에 아직 없으면 여기 적힌 값을 쓴다.
    public decimal CapoFirstCost { get; set; } = 30m;
    public decimal CapoCostGrowth { get; set; } = 5m;

    // 조원이 뜯고 걷는 빠르기에 곱한다.
    public double CapoCrewPaceRatio { get; set; } = 1.5d;

    // 아래는 카드의 값이다.
    public int CardFirstPieces { get; set; }
    public double CardPieceGrowth { get; set; }
    public int CardSlotCount { get; set; }
    public double ChargePeriodSeconds { get; set; }
    public double ChargeSeconds { get; set; }
    public double ChargeSpeedRatio { get; set; }
    public double RaidPeriodSeconds { get; set; }
    public double RaidPieceRatio { get; set; }
    public double ShotPeriodSeconds { get; set; }
    public double ShotPieceRatio { get; set; }
    public double TunnelPeriodSeconds { get; set; }
    public double TunnelSeconds { get; set; }
    public double TunnelPerSecond { get; set; }
    public double DominoPieceRatio { get; set; }
    public double FlightSeconds { get; set; }
    public double OvertimeSpeedRatio { get; set; }
    public double JawsBiteTimeRatio { get; set; }
    public double CardGoldChance { get; set; }
    public int CardGoldMultiplier { get; set; }
    public double ShovelPerSecond { get; set; }
    public double MightLiftRatio { get; set; }
    public int SynergyAntCount { get; set; }
    public double RushExtendSeconds { get; set; }
    public double RushLimitSeconds { get; set; }
    public double EndlessRushSpeedRatio { get; set; }
    public double QuakePieceRatio { get; set; }
    public double CrackSeconds { get; set; }
    public double CrackBiteRatio { get; set; }
    public double AllOutSeconds { get; set; }
    public double AllOutBiteRatio { get; set; }
    public double PremiumSeconds { get; set; }
    public double PremiumPriceRatio { get; set; }
    public double WhistleSeconds { get; set; }
    public double WhistleSpeedRatio { get; set; }

    // 아래 일곱은 서버에 아직 없으면 여기 적힌 값을 쓴다. 시간과 상납금의 비율은 줄어든 뒤의 몫이다.
    public double CommandPeriodSeconds { get; set; } = 10d;
    public double CommandSeconds { get; set; } = 4d;
    public double CommandBiteRatio { get; set; } = 1.5d;
    public decimal LoyaltyFightRatio { get; set; } = 1.1m;
    public double FirstAidTimeRatio { get; set; } = 0.5d;
    public decimal BackDealTollRatio { get; set; } = 0.8m;
    public double HoneyMealSpeedRatio { get; set; } = 1.5d;
}
