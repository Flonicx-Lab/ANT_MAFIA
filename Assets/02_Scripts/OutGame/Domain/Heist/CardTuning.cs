// 카드 효과의 값이다. 서버 가격표에 올리기 전까지 여기 한곳에서 바꾼다.
public class CardTuning
{
    public double ChargePeriodSeconds { get; set; } = 12d;
    public double ChargeSeconds { get; set; } = 3d;
    public double ChargeSpeedRatio { get; set; } = 2d;
    public double RaidPeriodSeconds { get; set; } = 10d;
    public double RaidPieceRatio { get; set; } = 0.05d;
    public double ShotPeriodSeconds { get; set; } = 8d;
    public double ShotPieceRatio { get; set; } = 0.03d;
    public double TunnelPeriodSeconds { get; set; } = 15d;
    public double TunnelSeconds { get; set; } = 5d;
    public double TunnelPerSecond { get; set; } = 1.2d;
    public double SweepPeriodSeconds { get; set; } = 10d;
    public double DominoPieceRatio { get; set; } = 0.25d;
    public double FlightSeconds { get; set; } = 0.8d;
    public double OvertimeSpeedRatio { get; set; } = 1.1d;
    public double JawsBiteTimeRatio { get; set; } = 0.9d;
    public double GoldChance { get; set; } = 0.1d;
    public int GoldMultiplier { get; set; } = 3;
    public double ShovelPerSecond { get; set; } = 1d;
    public double BigPalmRadiusRatio { get; set; } = 1.5d;
    public double MightLiftRatio { get; set; } = 1.2d;
    public int SynergyAntCount { get; set; } = 5;
    public double RushExtendSeconds { get; set; } = 0.1d;
    public double RushLimitSeconds { get; set; } = 6d;
    public double EndlessRushSpeedRatio { get; set; } = 2.5d;
    public double QuakePieceRatio { get; set; } = 0.15d;
    public double CrackSeconds { get; set; } = 5d;
    public double CrackBiteRatio { get; set; } = 2d;
}
