using System;
using System.Collections.Generic;
using NUnit.Framework;

// 자동 영입 확정 스펙의 시작 단계, 2초 간격, 종류 교대와 방침 비율, 일시정지, 집결 중 정지를 확인한다.
public class AutoHireTests
{
    private const int DonutStageIndex = 1;
    private const int MelonStageIndex = 2;
    private const int CarStageIndex = 3;

    [Test]
    public void 도넛에서는_2초가_지나도_자동으로_영입하지_않는다()
    {
        Organization organization = CreateOrganization(DonutStageIndex, 1000m);
        var autoHire = new AutoHire();

        Assert.IsFalse(autoHire.TryAdvance(organization, 30m, out _));
        Assert.AreEqual(1000m, organization.Balance.Amount);
    }

    [Test]
    public void 수박에서는_2초가_지나야_한_번_영입하고_영입가만큼_잔액이_준다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 1000m);
        var autoHire = new AutoHire();
        decimal cost = organization.HireCost.Amount;

        Assert.IsFalse(autoHire.TryAdvance(organization, 1.9m, out _));
        Assert.IsTrue(autoHire.TryAdvance(organization, 0.1m, out Recruitment recruitment));
        Assert.AreEqual(cost, recruitment.Cost.Amount);
        Assert.AreEqual(1000m - cost, organization.Balance.Amount);
    }

    [Test]
    public void 한_프레임에_시간이_많이_흘러도_한_번만_영입한다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 1000m);
        var autoHire = new AutoHire();
        autoHire.TryAdvance(organization, 10m, out _);

        Assert.IsFalse(autoHire.TryAdvance(organization, 1.9m, out _));
        Assert.AreEqual(2, organization.CreateSnapshot().HireCount);
    }

    [Test]
    public void 운반개미와_장수개미를_번갈아_영입한다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 1000m);
        var autoHire = new AutoHire();

        Assert.AreEqual(AntKind.Carrier, autoHire.GetNextKind(HirePolicy.Balance));
        autoHire.TryAdvance(organization, 2m, out Recruitment first);
        Assert.AreEqual(AntKind.Soldier, autoHire.GetNextKind(HirePolicy.Balance));
        autoHire.TryAdvance(organization, 2m, out Recruitment second);

        Assert.AreEqual(AntKind.Carrier, FindKind(organization, first.SquadId));
        Assert.AreEqual(AntKind.Soldier, FindKind(organization, second.SquadId));
        Assert.AreEqual(AntKind.Carrier, autoHire.GetNextKind(HirePolicy.Balance));
    }

    [Test]
    public void 잔액이_모자라면_영입하지_않고_종류도_바꾸지_않는다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 0m);
        var autoHire = new AutoHire();

        Assert.IsFalse(autoHire.TryAdvance(organization, 2m, out _));
        Assert.AreEqual(AntKind.Carrier, autoHire.GetNextKind(HirePolicy.Balance));
        Assert.AreEqual(0m, organization.Balance.Amount);
    }

    [Test]
    public void 돈이_모자라_기다리다가_잔액이_차면_바로_영입한다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 10m);
        var autoHire = new AutoHire();
        Assert.IsFalse(autoHire.TryAdvance(organization, 2m, out _));
        organization.SettleOnce(1, 1, out _);

        Assert.IsTrue(organization.Balance.CanAfford(organization.HireCost));
        Assert.IsTrue(autoHire.TryAdvance(organization, 0m, out _));
        Assert.AreEqual(AntKind.Soldier, autoHire.GetNextKind(HirePolicy.Balance));
    }

    [Test]
    public void 일시정지_중에는_시간이_지나도_잔액이_줄지_않는다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 1000m);
        var autoHire = new AutoHire();
        autoHire.TogglePause();

        Assert.IsTrue(autoHire.IsPaused);
        Assert.IsFalse(autoHire.TryAdvance(organization, 30m, out _));
        Assert.AreEqual(1000m, organization.Balance.Amount);
    }

    [Test]
    public void 일시정지를_풀면_다시_2초를_기다린_뒤_영입한다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 1000m);
        var autoHire = new AutoHire();
        autoHire.TogglePause();
        autoHire.TryAdvance(organization, 30m, out _);
        autoHire.TogglePause();

        Assert.IsFalse(autoHire.IsPaused);
        Assert.IsFalse(autoHire.TryAdvance(organization, 1.9m, out _));
        Assert.IsTrue(autoHire.TryAdvance(organization, 0.1m, out _));
    }

    [Test]
    public void 집결이_시작되면_영입하지_않는다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, 1000m, 100);
        var autoHire = new AutoHire();
        Assert.AreEqual(CommandFailure.None, organization.Rally());
        decimal balance = organization.Balance.Amount;

        Assert.IsFalse(autoHire.TryAdvance(organization, 30m, out _));
        Assert.AreEqual(balance, organization.Balance.Amount);
    }

    [TestCase(HirePolicy.Profit, 8, 2)]
    [TestCase(HirePolicy.Balance, 5, 5)]
    [TestCase(HirePolicy.Breakthrough, 2, 8)]
    public void 방침_비율대로_열_번을_영입한다(HirePolicy policy, int carrierCount, int soldierCount)
    {
        Organization organization = CreateOrganization(CarStageIndex, 100000m);
        organization.Segments.SetPolicy(policy);
        var autoHire = new AutoHire();

        int soldiers = CountHiredSoldiers(organization, autoHire, 10);

        Assert.AreEqual(soldierCount, soldiers);
        Assert.AreEqual(carrierCount, 10 - soldiers);
    }

    [Test]
    public void 방침을_바꾸면_기존_조는_그대로고_다음_영입부터_새_비율을_처음부터_센다()
    {
        Organization organization = CreateOrganization(CarStageIndex, 100000m);
        organization.Segments.SetPolicy(HirePolicy.Profit);
        var autoHire = new AutoHire();
        Assert.AreEqual(0, CountHiredSoldiers(organization, autoHire, 3));

        organization.Segments.SetPolicy(HirePolicy.Breakthrough);
        autoHire.RestartRatio();

        Assert.AreEqual(4, organization.SquadCount);
        Assert.AreEqual(AntKind.Soldier, autoHire.GetNextKind(HirePolicy.Breakthrough));
        Assert.AreEqual(4, CountHiredSoldiers(organization, autoHire, 5));
    }

    [Test]
    public void 다른_방침에_갔다가_돌아와도_순서를_처음부터_센다()
    {
        Organization organization = CreateOrganization(CarStageIndex, 100000m);
        organization.Segments.SetPolicy(HirePolicy.Profit);
        var autoHire = new AutoHire();
        CountHiredSoldiers(organization, autoHire, 3);

        autoHire.RestartRatio();
        autoHire.RestartRatio();

        Assert.AreEqual(0, CountHiredSoldiers(organization, autoHire, 4));
        Assert.AreEqual(AntKind.Soldier, autoHire.GetNextKind(HirePolicy.Profit));
    }

    private static int CountHiredSoldiers(Organization organization, AutoHire autoHire, int hireCount)
    {
        int soldiers = 0;

        for (int i = 0; i < hireCount; i++)
        {
            Assert.IsTrue(autoHire.TryAdvance(organization, 2m, out Recruitment recruitment));

            if (FindKind(organization, recruitment.SquadId) == AntKind.Soldier)
            {
                soldiers++;
            }
        }

        return soldiers;
    }

    private static AntKind FindKind(Organization organization, int squadId)
    {
        foreach (Squad squad in organization.CreateSnapshot().Squads)
        {
            if (squad.Id == squadId)
            {
                return squad.Kind;
            }
        }

        throw new InvalidOperationException($"조 {squadId}가 없습니다.");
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
