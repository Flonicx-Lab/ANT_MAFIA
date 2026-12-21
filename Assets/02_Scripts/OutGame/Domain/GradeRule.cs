// 등급 하나의 영입 확률과 운반량·근력 배수를 담는다.
public readonly struct GradeRule
{
    public int ChancePercent { get; }
    public decimal LoadMultiplier { get; }
    public decimal StrengthMultiplier { get; }

    public GradeRule(int chancePercent, decimal loadMultiplier, decimal strengthMultiplier)
    {
        ChancePercent = chancePercent;
        LoadMultiplier = loadMultiplier;
        StrengthMultiplier = strengthMultiplier;
    }
}
