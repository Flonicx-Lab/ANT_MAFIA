// 달 부하 넷의 값과 일하는 빠르기다. 서버에 아직 없으면 여기 적힌 값을 쓴다.
public class HenchmanTuning
{
    public decimal RoachCost { get; set; } = 12000m;
    public double RoachPeriodSeconds { get; set; } = 4d;

    // 지난번에 달린 뒤로 떨어진 돈의 이만큼을 더 찾아낸다.
    public double RoachFindRatio { get; set; } = 0.2d;

    public decimal FlyCost { get; set; } = 240000m;
    public double FlyPeriodSeconds { get; set; } = 2.4d;

    // 온전한 달에서 한 번에 떼는 몫이다.
    public double FlyPieceRatio { get; set; } = 0.011d;

    public decimal MantisCost { get; set; } = 440000m;
    public double MantisPeriodSeconds { get; set; } = 3.6d;
    public double MantisPieceRatio { get; set; } = 0.028d;

    public decimal StagCost { get; set; } = 560000m;
    public double StagPeriodSeconds { get; set; } = 2.5d;

    // 떠받칠 때마다 달을 들 수 있는 때가 이만큼 앞당겨지고, 한계 몫에서 멈춘다.
    public double StagLiftRatioPerPush { get; set; } = 0.08d;
    public double StagLiftRatioLimit { get; set; } = 0.8d;

    public decimal GetCost(Henchman henchman)
    {
        return henchman switch
        {
            Henchman.Fly => FlyCost,
            Henchman.Mantis => MantisCost,
            Henchman.Roach => RoachCost,
            _ => StagCost
        };
    }

    public double GetPeriodSeconds(Henchman henchman)
    {
        return henchman switch
        {
            Henchman.Fly => FlyPeriodSeconds,
            Henchman.Mantis => MantisPeriodSeconds,
            Henchman.Roach => RoachPeriodSeconds,
            _ => StagPeriodSeconds
        };
    }
}
