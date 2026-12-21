using System.Collections.Generic;

// 서버 기획표가 연결되기 전까지 쓸 기획서 v1.7의 첫 단계 규칙을 만든다.
public static class StarterRunRules
{
    public static RunRules Create()
    {
        StageRule[] stages = { new StageRule(1m, 3.25m) };
        var loadsByKind = new Dictionary<AntKind, decimal>
        {
            [AntKind.Carrier] = 1m,
            [AntKind.Soldier] = 0.75m,
        };
        var gradeRulesByGrade = new Dictionary<AntGrade, GradeRule>
        {
            [AntGrade.Common] = new GradeRule(94, 1m),
            [AntGrade.Rare] = new GradeRule(5, 2.16m),
            [AntGrade.Legendary] = new GradeRule(1, 4.6656m),
        };

        return new RunRules(stages, loadsByKind, gradeRulesByGrade);
    }
}
