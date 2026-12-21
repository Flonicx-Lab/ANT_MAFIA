using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// 지휘력과 지휘 범위 강화가 기획서 5.1의 단계, 가격, 효과를 지키는지 확인한다.
public class CommandUpgradeTests
{
    private const int SugarStageIndex = 0;
    private const int DonutStageIndex = 1;

    [Test]
    public void 각설탕에서는_강화를_살_수_없고_잔액이_그대로다()
    {
        Organization organization = Restore(SugarStageIndex, 1000m);

        CommandFailure failure = organization.Upgrade(CommandUpgrade.Power);

        Assert.AreEqual(CommandFailure.UpgradeLocked, failure);
        Assert.AreEqual(1000m, organization.Balance.Amount);
        Assert.AreEqual(0, organization.CommandLevels.PowerLevel);
    }

    [Test]
    public void 도넛에서_지휘력은_조각_단가의_8_24_60배로_3단계까지_오르고_4단계는_없다()
    {
        Organization organization = Restore(DonutStageIndex, 1000m);
        var paidCosts = new List<decimal>();

        for (int i = 0; i < CommandLevels.MaxLevel; i++)
        {
            organization.TryGetUpgradeCost(CommandUpgrade.Power, out Money cost);
            paidCosts.Add(cost.Amount);
            Assert.AreEqual(CommandFailure.None, organization.Upgrade(CommandUpgrade.Power));
        }

        CollectionAssert.AreEqual(new[] { 16m, 48m, 120m }, paidCosts);
        Assert.AreEqual(3, organization.CommandLevels.PowerLevel);
        Assert.IsFalse(organization.TryGetUpgradeCost(CommandUpgrade.Power, out _));
        Assert.AreEqual(CommandFailure.UpgradeMaxed, organization.Upgrade(CommandUpgrade.Power));
        Assert.AreEqual(1000m - 184m, organization.Balance.Amount);
    }

    [Test]
    public void 지휘_범위는_1단계에서_시작해_첫_구매가_2단계_가격이다()
    {
        Organization organization = Restore(DonutStageIndex, 1000m);

        Assert.AreEqual(1, organization.CommandLevels.RangeLevel);
        organization.TryGetUpgradeCost(CommandUpgrade.Range, out Money cost);
        Assert.AreEqual(48m, cost.Amount);

        organization.Upgrade(CommandUpgrade.Range);
        organization.Upgrade(CommandUpgrade.Range);

        Assert.AreEqual(3, organization.CommandLevels.RangeLevel);
        Assert.AreEqual(1000m - 48m - 120m, organization.Balance.Amount);
        Assert.AreEqual(CommandFailure.UpgradeMaxed, organization.Upgrade(CommandUpgrade.Range));
    }

    [Test]
    public void 돈이_모자라면_구매가_거절되고_잔액과_단계가_그대로다()
    {
        Organization organization = Restore(DonutStageIndex, 15.99m);

        CommandFailure failure = organization.Upgrade(CommandUpgrade.Power);

        Assert.AreEqual(CommandFailure.InsufficientBalance, failure);
        Assert.AreEqual(15.99m, organization.Balance.Amount);
        Assert.AreEqual(0, organization.CommandLevels.PowerLevel);
    }

    [Test]
    public void 지휘력_단계마다_지휘_한_번이_보내는_시간이_0_1초씩_늘어난다()
    {
        Organization organization = Restore(DonutStageIndex, 1000m);
        var bonuses = new List<decimal> { organization.CommandLevels.BonusSeconds };

        for (int i = 0; i < CommandLevels.MaxLevel; i++)
        {
            organization.Upgrade(CommandUpgrade.Power);
            bonuses.Add(organization.CommandLevels.BonusSeconds);
        }

        CollectionAssert.AreEqual(new[] { 0m, 0.1m, 0.2m, 0.3m }, bonuses);
    }

    [TestCase(1, 5, 2)]
    [TestCase(1, 100, 3)]
    [TestCase(2, 99, 4)]
    [TestCase(3, 150, 8)]
    public void 한_번에_움직이는_조_수는_1_더하기_L_더하기_내림_N_곱하기_L_나누기_100이다(
        int rangeLevel, int movingSquadCount, int expected)
    {
        Organization organization = Restore(DonutStageIndex, 1000m);

        for (int level = CommandLevels.StartingRangeLevel; level < rangeLevel; level++)
        {
            organization.Upgrade(CommandUpgrade.Range);
        }

        Assert.AreEqual(expected, organization.CommandLevels.CalculateTargetCount(movingSquadCount));
    }

    [Test]
    public void 단계가_넘어가도_강화_단계가_유지된다()
    {
        Organization organization = Restore(DonutStageIndex, 1000m, 18);
        organization.Upgrade(CommandUpgrade.Power);
        organization.Upgrade(CommandUpgrade.Range);

        organization.Rally();
        organization.SellBodyOnce(out _);

        Assert.AreEqual(CommandFailure.None, organization.AdvanceStage());
        Assert.AreEqual(1, organization.CommandLevels.PowerLevel);
        Assert.AreEqual(2, organization.CommandLevels.RangeLevel);
    }

    [Test]
    public void 진행_상태에_강화_단계가_남고_그대로_복원된다()
    {
        Organization organization = Restore(DonutStageIndex, 1000m);
        organization.Upgrade(CommandUpgrade.Power);
        organization.Upgrade(CommandUpgrade.Range);

        var restored = new Organization(CreateRules(), new Random(0), organization.CreateSnapshot());

        Assert.AreEqual(1, restored.CommandLevels.PowerLevel);
        Assert.AreEqual(2, restored.CommandLevels.RangeLevel);
    }

    [TestCase(-1, 1)]
    [TestCase(4, 1)]
    [TestCase(0, 0)]
    [TestCase(0, 4)]
    public void 범위_밖의_강화_단계로는_복원하지_못한다(int powerLevel, int rangeLevel)
    {
        var snapshot = new ProgressSnapshot(
            new Money(0m), new Money(0m), 1, CreateSquads(1), DonutStageIndex, null, powerLevel, rangeLevel);

        Assert.Throws<InvalidDataException>(() => new Organization(CreateRules(), new Random(0), snapshot));
    }

    private static Organization Restore(int stageIndex, decimal balance, int squadCount = 1)
    {
        var snapshot = new ProgressSnapshot(
            new Money(balance), new Money(balance), squadCount, CreateSquads(squadCount), stageIndex);

        return new Organization(CreateRules(), new Random(0), snapshot);
    }

    private static List<Squad> CreateSquads(int count)
    {
        var squads = new List<Squad>();

        for (int i = 1; i <= count; i++)
        {
            squads.Add(new Squad(i, AntKind.Carrier, AntGrade.Common));
        }

        return squads;
    }

    private static RunRules CreateRules()
    {
        var stages = new[]
        {
            new StageRule(1m, 3.25m, 5m, 50m),
            new StageRule(2m, 3.25m * 0.81m, 18m, 360m),
            new StageRule(4m, 3.25m * 0.81m * 0.81m, 42m, 1680m),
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

        return new RunRules(stages, kindRulesByKind, gradeRulesByGrade, new[] { 8m, 24m, 60m });
    }
}
