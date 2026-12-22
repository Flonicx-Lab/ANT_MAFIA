// 개미의 속도, 힘, 구멍처럼 가격이 아닌 계산 값이다.
public class HeistTuning
{
    public int StartingWorkerCount { get; set; }
    public double PlaceIntervalSeconds { get; set; }
    public double JawSpeedPerLevel { get; set; }
    public double WalkSpeedPerLevel { get; set; }
    public double CritChancePerLevel { get; set; }
    public int CritMultiplier { get; set; }
    public int SoldierBiteAmount { get; set; }
    public double SoldierBiteTimeRatio { get; set; }
    public double WingedWalkTimeRatio { get; set; }
    public double HoneyRoadSpeedRatio { get; set; }
    public double HolePerSecond { get; set; }
    public double HoleWidthRate { get; set; }
    public double HoneyPotRate { get; set; }
    public double SecondHoleRate { get; set; }
    public int HoleBacklogLimit { get; set; }
    public decimal CollectorPiecesPerSecond { get; set; }
    public decimal BargainRatePerCount { get; set; }
    public int BagBiteAmount { get; set; }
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
}
