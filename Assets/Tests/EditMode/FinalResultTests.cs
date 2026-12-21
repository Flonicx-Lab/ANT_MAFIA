using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// 최종 결산 확정 스펙의 판 끝 판정, 최대 군단 규모, 성숙 횟수, 복원을 확인한다.
public class FinalResultTests
{
    private const int MelonStageIndex = 2;
    private const int EarthStageIndex = 4;

    [Test]
    public void 지구_본체를_팔면_판이_끝나고_다시_팔아도_돈이_늘지_않는다()
    {
        Organization organization = CreateOrganization(EarthStageIndex, CreateCommonSquads(139));
        organization.Rally();

        Assert.IsFalse(organization.IsCleared);
        organization.SellBodyOnce(out _);
        decimal balanceAfterSale = organization.Balance.Amount;

        Assert.IsTrue(organization.IsCleared);
        Assert.AreEqual(CommandFailure.BodyAlreadySold, organization.SellBodyOnce(out _));
        Assert.AreEqual(CommandFailure.FinalStage, organization.AdvanceStage());
        Assert.AreEqual(balanceAfterSale, organization.Balance.Amount);
    }

    [Test]
    public void 지구_전_단계에서_본체를_팔면_판이_끝나지_않는다()
    {
        Organization organization = CreateOrganization(0, CreateCommonSquads(5));
        organization.Rally();

        organization.SellBodyOnce(out _);

        Assert.IsFalse(organization.IsCleared);
    }

    [Test]
    public void 확정_전에_꺼진_끝난_판을_열면_끝난_채로_열려_지구_본체를_다시_팔_수_없다()
    {
        Organization cleared = CreateOrganization(EarthStageIndex, CreateCommonSquads(139));
        cleared.Rally();
        cleared.SellBodyOnce(out _);
        ProgressSnapshot snapshot = cleared.CreateSnapshot();

        var restored = new Organization(CreateRules(), new Random(0), snapshot);

        Assert.IsTrue(snapshot.IsCleared);
        Assert.IsTrue(restored.IsCleared);
        Assert.AreEqual(CommandFailure.BodyAlreadySold, restored.SellBodyOnce(out _));
        Assert.AreEqual(cleared.Balance.Amount, restored.Balance.Amount);
    }

    [Test]
    public void 마지막_단계가_아닌데_끝난_판으로_저장돼_있으면_열지_않는다()
    {
        var snapshot = new ProgressSnapshot(
            new Money(0m), new Money(0m), 1, CreateCommonSquads(1), MelonStageIndex, isCleared: true);

        Assert.Throws<InvalidDataException>(() => new Organization(CreateRules(), new Random(0), snapshot));
    }

    [Test]
    public void 영입하면_최대_군단_규모가_늘고_합성으로_조가_줄어도_그대로다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, CreateCommonSquads(2));

        Assert.AreEqual(2, organization.PeakSquadCount);
        organization.Hire(AntKind.Carrier, out _);
        Assert.AreEqual(3, organization.PeakSquadCount);

        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        organization.CompleteMerge(1, 2, out _);

        Assert.AreEqual(2, organization.SquadCount);
        Assert.AreEqual(3, organization.PeakSquadCount);
    }

    [Test]
    public void 새_판의_최대_군단_규모는_1이다()
    {
        Assert.AreEqual(1, new Organization(CreateRules(), new Random(0)).PeakSquadCount);
    }

    [Test]
    public void 합성으로_생긴_조가_성숙할_때마다_성숙_횟수가_하나씩_는다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, CreateCommonSquads(4));
        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        organization.ReserveMerge(new MergePair(3, 4, AntKind.Carrier, AntGrade.Common));
        organization.CompleteMerge(1, 2, out _);
        organization.CompleteMerge(3, 4, out _);

        organization.AdvanceGrowth(29m);
        Assert.AreEqual(0, organization.MaturityCount);

        organization.AdvanceGrowth(1m);
        organization.AdvanceGrowth(30m);
        Assert.AreEqual(2, organization.MaturityCount);
    }

    [Test]
    public void 저장한_최대_군단_규모와_성숙_횟수로_이어_간다()
    {
        var snapshot = new ProgressSnapshot(
            new Money(0m),
            new Money(0m),
            2,
            CreateCommonSquads(2),
            MelonStageIndex,
            peakSquadCount: 7,
            maturityCount: 3);

        var organization = new Organization(CreateRules(), new Random(0), snapshot);

        Assert.AreEqual(7, organization.PeakSquadCount);
        Assert.AreEqual(3, organization.MaturityCount);
        Assert.AreEqual(7, organization.CreateSnapshot().PeakSquadCount);
        Assert.AreEqual(3, organization.CreateSnapshot().MaturityCount);
    }

    [Test]
    public void 저장된_최대_군단_규모가_지금_조_수보다_작으면_지금_조_수로_연다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, CreateCommonSquads(4));

        Assert.AreEqual(4, organization.PeakSquadCount);
    }

    private static Squad[] CreateCommonSquads(int count)
    {
        var squads = new Squad[count];

        for (int i = 0; i < count; i++)
        {
            squads[i] = new Squad(i + 1, AntKind.Carrier, AntGrade.Common);
        }

        return squads;
    }

    private static Organization CreateOrganization(int stageIndex, params Squad[] squads)
    {
        var snapshot = new ProgressSnapshot(
            new Money(100000m),
            new Money(100000m),
            squads.Length,
            squads,
            stageIndex);

        return new Organization(CreateRules(), new Random(0), snapshot);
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
}
