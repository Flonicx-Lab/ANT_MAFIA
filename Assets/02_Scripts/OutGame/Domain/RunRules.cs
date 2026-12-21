using System.Collections.Generic;

// 한 판 동안 바뀌지 않는 규칙으로 가격과 등급을 계산한다.
public class RunRules
{
    private readonly List<StageRule> _stages;
    private readonly Dictionary<AntKind, decimal> _loadsByKind;
    private readonly Dictionary<AntGrade, GradeRule> _gradeRulesByGrade;

    // 넘겨받은 컬렉션이 나중에 바뀌어도 판의 규칙이 흔들리지 않게 복사한다.
    public RunRules(
        IEnumerable<StageRule> stages,
        IDictionary<AntKind, decimal> loadsByKind,
        IDictionary<AntGrade, GradeRule> gradeRulesByGrade)
    {
        _stages = new List<StageRule>(stages);
        _loadsByKind = new Dictionary<AntKind, decimal>(loadsByKind);
        _gradeRulesByGrade = new Dictionary<AntGrade, GradeRule>(gradeRulesByGrade);
    }

    public Money CalculateHireCost(int stageIndex, int hireCount)
    {
        StageRule stage = _stages[stageIndex];

        return new Money(stage.PiecePrice * (1 + stage.HireCostGrowth * hireCount));
    }

    public Money CalculateSaleAmount(int stageIndex, Squad squad)
    {
        decimal load = _loadsByKind[squad.Kind] * _gradeRulesByGrade[squad.Grade].LoadMultiplier;

        return new Money(_stages[stageIndex].PiecePrice * load);
    }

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
