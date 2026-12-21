using System.Collections.Generic;

// 한 판 동안 바뀌지 않는 규칙으로 가격, 근력, 등급을 계산한다.
public class RunRules
{
    private const decimal MergedPairCount = 2m;
    private const decimal ImmatureLoadRatio = 0.90m;

    private readonly List<StageRule> _stages;
    private readonly Dictionary<AntKind, AntKindRule> _kindRulesByKind;
    private readonly Dictionary<AntGrade, GradeRule> _gradeRulesByGrade;

    // 넘겨받은 컬렉션이 나중에 바뀌어도 판의 규칙이 흔들리지 않게 복사한다.
    public RunRules(
        IEnumerable<StageRule> stages,
        IDictionary<AntKind, AntKindRule> kindRulesByKind,
        IDictionary<AntGrade, GradeRule> gradeRulesByGrade)
    {
        _stages = new List<StageRule>(stages);
        _kindRulesByKind = new Dictionary<AntKind, AntKindRule>(kindRulesByKind);
        _gradeRulesByGrade = new Dictionary<AntGrade, GradeRule>(gradeRulesByGrade);
    }

    public int StageCount => _stages.Count;

    public Money CalculateHireCost(int stageIndex, int hireCount)
    {
        StageRule stage = _stages[stageIndex];

        return new Money(stage.PiecePrice * (1 + stage.HireCostGrowth * hireCount));
    }

    public Money CalculateSaleAmount(int stageIndex, Squad squad)
    {
        decimal baseLoad = _kindRulesByKind[squad.Kind].Load;
        decimal load = squad.IsMature
            ? baseLoad * _gradeRulesByGrade[squad.Grade].LoadMultiplier
            : baseLoad * _gradeRulesByGrade[squad.Grade - 1].LoadMultiplier * MergedPairCount * ImmatureLoadRatio;

        return new Money(_stages[stageIndex].PiecePrice * load);
    }

    public decimal CalculateStrength(Squad squad)
    {
        decimal baseStrength = _kindRulesByKind[squad.Kind].Strength;

        if (squad.IsMature)
        {
            return baseStrength * _gradeRulesByGrade[squad.Grade].StrengthMultiplier;
        }

        return baseStrength * _gradeRulesByGrade[squad.Grade - 1].StrengthMultiplier * MergedPairCount;
    }

    public decimal GetRequiredStrength(int stageIndex) => _stages[stageIndex].RequiredStrength;

    public Money GetBodyPrice(int stageIndex) => new Money(_stages[stageIndex].BodyPrice);

    // percentRoll은 0부터 99까지다.
    public AntGrade GetGrade(int percentRoll)
    {
        int commonLimit = _gradeRulesByGrade[AntGrade.Common].ChancePercent;
        int rareLimit = commonLimit + _gradeRulesByGrade[AntGrade.Rare].ChancePercent;

        if (percentRoll < commonLimit)
        {
            return AntGrade.Common;
        }

        return percentRoll < rareLimit ? AntGrade.Rare : AntGrade.Legendary;
    }
}
