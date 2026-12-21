using System.Collections.Generic;

// 한 판 동안 바뀌지 않는 규칙으로 가격, 근력, 등급을 계산한다.
public class RunRules
{
    private const decimal MergedPairCount = 2m;
    private const decimal ImmatureLoadRatio = 0.90m;

    private readonly List<StageRule> _stages;
    private readonly Dictionary<AntKind, AntKindRule> _kindRulesByKind;
    private readonly Dictionary<AntGrade, GradeRule> _gradeRulesByGrade;

    // 강화 레벨 1부터 차례로, 그 레벨에 도달하는 가격이 조각 단가의 몇 배인지 담는다.
    private readonly List<decimal> _upgradePriceMultipliers;

    // 넘겨받은 컬렉션이 나중에 바뀌어도 판의 규칙이 흔들리지 않게 복사한다.
    // 강화 가격 배수가 없으면 강화 가격을 묻는 순간 예외가 난다. 강화를 쓰지 않는 시험만 생략한다.
    public RunRules(
        IEnumerable<StageRule> stages,
        IDictionary<AntKind, AntKindRule> kindRulesByKind,
        IDictionary<AntGrade, GradeRule> gradeRulesByGrade,
        IEnumerable<decimal> upgradePriceMultipliers = null)
    {
        _stages = new List<StageRule>(stages);
        _kindRulesByKind = new Dictionary<AntKind, AntKindRule>(kindRulesByKind);
        _gradeRulesByGrade = new Dictionary<AntGrade, GradeRule>(gradeRulesByGrade);
        _upgradePriceMultipliers = new List<decimal>(upgradePriceMultipliers ?? new decimal[0]);
    }

    public int StageCount => _stages.Count;

    // 가격은 강화를 사는 그 단계의 조각 단가를 기준으로 한다.
    public Money CalculateUpgradeCost(int stageIndex, int nextLevel)
    {
        return new Money(_stages[stageIndex].PiecePrice * _upgradePriceMultipliers[nextLevel - 1]);
    }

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
