using System;
using System.Collections.Generic;
using NUnit.Framework;

// 자동 지휘 확정 스펙의 시작 단계, 0.5초 간격, 한 박자 한 번, 집결 중 정지, 단계 전환 뒤 유지를 확인한다.
public class AutoCommandTests
{
    private const int SugarStageIndex = 0;
    private const int DonutStageIndex = 1;

    [Test]
    public void 각설탕에서는_시간이_지나도_자동으로_지휘하지_않는다()
    {
        Organization organization = CreateOrganization(SugarStageIndex, 0m);
        var autoCommand = new AutoCommand();

        Assert.IsFalse(autoCommand.TryAdvance(organization, 30m));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(4)]
    public void 도넛부터_마지막_단계까지_0점5초마다_한_번_지휘한다(int stageIndex)
    {
        Organization organization = CreateOrganization(stageIndex, 0m);
        var autoCommand = new AutoCommand();

        Assert.IsFalse(autoCommand.TryAdvance(organization, 0.49m));
        Assert.IsTrue(autoCommand.TryAdvance(organization, 0.01m));
        Assert.IsFalse(autoCommand.TryAdvance(organization, 0.49m));
        Assert.IsTrue(autoCommand.TryAdvance(organization, 0.01m));
    }

    [Test]
    public void 도움_납품이_없어도_도넛에서_지휘_범위_1단계로_두_조를_지휘한다()
    {
        Organization organization = CreateOrganization(DonutStageIndex, 0m);

        Assert.IsFalse(organization.CanHoldCommand);
        Assert.AreEqual(1, organization.CommandLevels.RangeLevel);
        Assert.AreEqual(2, organization.CommandLevels.CalculateTargetCount(3));
        Assert.IsTrue(new AutoCommand().TryAdvance(organization, 0.5m));
    }

    [Test]
    public void 한_프레임에_시간이_많이_흘러도_밀린_지휘를_몰아서_하지_않는다()
    {
        Organization organization = CreateOrganization(DonutStageIndex, 0m);
        var autoCommand = new AutoCommand();

        Assert.IsTrue(autoCommand.TryAdvance(organization, 1.6m));
        Assert.IsFalse(autoCommand.TryAdvance(organization, 0.39m));
        Assert.IsTrue(autoCommand.TryAdvance(organization, 0.01m));
    }

    [Test]
    public void 처음으로_되돌리면_쌓인_시간을_버린다()
    {
        Organization organization = CreateOrganization(DonutStageIndex, 0m);
        var autoCommand = new AutoCommand();
        autoCommand.TryAdvance(organization, 0.4m);

        autoCommand.Reset();

        Assert.IsFalse(autoCommand.TryAdvance(organization, 0.4m));
        Assert.IsTrue(autoCommand.TryAdvance(organization, 0.1m));
    }

    [Test]
    public void 집결이_시작되면_지휘하지_않고_다음_단계에서_다시_이어진다()
    {
        Organization organization = CreateOrganization(DonutStageIndex, 0m, 100);
        var autoCommand = new AutoCommand();
        Assert.AreEqual(CommandFailure.None, organization.Rally());

        Assert.IsFalse(autoCommand.TryAdvance(organization, 30m));

        organization.SellBodyOnce(out _);
        Assert.AreEqual(CommandFailure.None, organization.AdvanceStage());
        Assert.IsTrue(autoCommand.TryAdvance(organization, 0.5m));
    }

    private static Organization CreateOrganization(int stageIndex, decimal balance, int squadCount = 1)
    {
        var squads = new Squad[squadCount];

        for (int i = 0; i < squadCount; i++)
        {
            squads[i] = new Squad(i + 1, AntKind.Carrier, AntGrade.Common);
        }

        var snapshot = new ProgressSnapshot(new Money(balance), new Money(balance), squadCount, squads, stageIndex);

        return new Organization(CreateRules(), new FixedRandom(0), snapshot);
    }

    private static RunRules CreateRules()
    {
        var stages = new[]
        {
            new StageRule(1m, 3.25m, 5m, 50m),
            new StageRule(2m, 3.25m * 0.81m, 18m, 360m),
            new StageRule(4m, 3.25m * 0.81m * 0.81m, 42m, 1680m),
            new StageRule(8m, 3.25m * 0.81m * 0.81m * 0.81m, 80m, 6400m),
            new StageRule(16m, 3.25m * 0.81m * 0.81m * 0.81m * 0.81m, 139m, 22240m),
        };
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

    private class FixedRandom : Random
    {
        private readonly int _roll;

        public FixedRandom(int roll)
        {
            _roll = roll;
        }

        public override int Next(int maxValue) => _roll;
    }
}
