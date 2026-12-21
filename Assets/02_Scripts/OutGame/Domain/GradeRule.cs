// 등급 하나의 영입 확률과 운반량 배수를 담는다.
public readonly struct GradeRule
{
    public int ChancePercent { get; }
    public decimal LoadMultiplier { get; }

    public GradeRule(int chancePercent, decimal loadMultiplier)
    {
        ChancePercent = chancePercent;
        LoadMultiplier = loadMultiplier;
    }
}
