using System.Collections.Generic;

// 서버 기획표가 연결되기 전까지 쓸 기획서 v1.7의 첫 단계 규칙을 만든다.
public static class StarterRunRules
{
    public static RunRules Create()
    {
        StageRule[] stages = { new StageRule(1m, 3.25m, 5m) };
        var kindRulesByKind = new Dictionary<AntKind, AntKindRule>
        {
            [AntKind.Carrier] = new AntKindRule(1m, 1m),
            [AntKind.Soldier] = new AntKindRule(0.75m, 1.30m),
        };
        var gradeRulesByGrade = new Dictionary<AntGrade, GradeRule>
        {
            [AntGrade.Common] = new GradeRule(94, 1m, 1m),
            [AntGrade.Rare] = new GradeRule(5, 2.16m, 2.02m),
            [AntGrade.Legendary] = new GradeRule(1, 4.6656m, 4.0804m),
        };

        return new RunRules(stages, kindRulesByKind, gradeRulesByGrade);
    }
}
