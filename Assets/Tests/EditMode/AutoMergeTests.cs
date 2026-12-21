using System;
using System.Collections.Generic;
using NUnit.Framework;

// 자동 합성 확정 스펙의 시작 단계, 10초 간격, 명단 순서, 합성 상한, 수동 예약과의 공유를 확인한다.
public class AutoMergeTests
{
    private const int MelonStageIndex = 2;
    private const int CarStageIndex = 3;

    [Test]
    public void 수박에서는_10초가_지나도_자동으로_예약하지_않는다()
    {
        Organization organization = CreateOrganization(MelonStageIndex, CreateCommons(1, 2));
        var autoMerge = new AutoMerge();

        Assert.IsFalse(autoMerge.TryAdvance(organization, 30m, out _));
    }

    [Test]
    public void 자동차에서는_10초가_지나야_한_쌍을_예약한다()
    {
        Organization organization = CreateOrganization(CarStageIndex, CreateCommons(1, 2));
        var autoMerge = new AutoMerge();

        Assert.IsFalse(autoMerge.TryAdvance(organization, 9.9m, out _));
        Assert.IsTrue(autoMerge.TryAdvance(organization, 0.1m, out MergePair pair));
        Assert.AreEqual(CommandFailure.None, organization.ReserveMerge(pair));
    }

    [Test]
    public void 예약한_뒤_10초_안에는_두_번째_쌍을_예약하지_않는다()
    {
        Organization organization = CreateOrganization(CarStageIndex, CreateCommons(1, 2, 3, 4));
        var autoMerge = new AutoMerge();
        autoMerge.TryAdvance(organization, 10m, out MergePair firstPair);
        organization.ReserveMerge(firstPair);

        Assert.IsFalse(autoMerge.TryAdvance(organization, 9.9m, out _));
        Assert.IsTrue(autoMerge.TryAdvance(organization, 0.1m, out MergePair secondPair));
        Assert.AreEqual(CommandFailure.None, organization.ReserveMerge(secondPair));
    }

    [Test]
    public void 명단에서_먼저_짝이_맞는_두_조부터_고른다()
    {
        Organization organization = CreateOrganization(CarStageIndex, CreateCommons(7, 8, 1, 2));
        var autoMerge = new AutoMerge();

        autoMerge.TryAdvance(organization, 10m, out MergePair pair);

        Assert.AreEqual(1, pair.FirstSquadId);
        Assert.AreEqual(2, pair.SecondSquadId);
    }

    [Test]
    public void 합성으로_빈_번호가_생겨도_새로_생긴_조보다_앞선_조를_먼저_고른다()
    {
        Organization organization = CreateOrganization(CarStageIndex, CreateCommons(1, 2, 3, 4));
        var autoMerge = new AutoMerge();
        autoMerge.TryAdvance(organization, 10m, out MergePair firstPair);
        organization.ReserveMerge(firstPair);
        organization.CompleteMerge(firstPair.FirstSquadId, firstPair.SecondSquadId, out _);

        autoMerge.TryAdvance(organization, 10m, out MergePair secondPair);

        Assert.AreEqual(3, secondPair.FirstSquadId);
        Assert.AreEqual(4, secondPair.SecondSquadId);
    }

    [Test]
    public void 합성_상한의_기본값은_전설까지다()
    {
        Organization organization = CreateOrganization(CarStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Rare),
            new Squad(2, AntKind.Carrier, AntGrade.Rare));
        var autoMerge = new AutoMerge();

        Assert.AreEqual(AntGrade.Legendary, autoMerge.MaxResultGrade);
        Assert.IsTrue(autoMerge.TryAdvance(organization, 10m, out MergePair pair));
        Assert.AreEqual(AntGrade.Legendary, pair.ResultGrade);
    }

    [Test]
    public void 상한을_희귀로_바꾸면_희귀_두_조는_그대로_두고_일반_두_조만_합친다()
    {
        Organization organization = CreateOrganization(CarStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Rare),
            new Squad(2, AntKind.Carrier, AntGrade.Rare),
            new Squad(3, AntKind.Carrier, AntGrade.Common),
            new Squad(4, AntKind.Carrier, AntGrade.Common));
        var autoMerge = new AutoMerge();

        autoMerge.ToggleMaxResultGrade();

        Assert.AreEqual(AntGrade.Rare, autoMerge.MaxResultGrade);
        Assert.IsTrue(autoMerge.TryAdvance(organization, 10m, out MergePair pair));
        Assert.AreEqual(3, pair.FirstSquadId);
        Assert.AreEqual(AntGrade.Rare, pair.ResultGrade);
    }

    [Test]
    public void 상한이_희귀이고_희귀_두_조만_있으면_예약하지_않으며_다시_누르면_전설까지로_돌아간다()
    {
        Organization organization = CreateOrganization(CarStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Rare),
            new Squad(2, AntKind.Carrier, AntGrade.Rare));
        var autoMerge = new AutoMerge();
        autoMerge.ToggleMaxResultGrade();

        Assert.IsFalse(autoMerge.TryAdvance(organization, 10m, out _));

        autoMerge.ToggleMaxResultGrade();

        Assert.AreEqual(AntGrade.Legendary, autoMerge.MaxResultGrade);
        Assert.IsTrue(autoMerge.TryAdvance(organization, 0m, out _));
    }

    [Test]
    public void 수동으로_예약된_조는_자동_합성이_다시_고르지_않는다()
    {
        Organization organization = CreateOrganization(CarStageIndex, CreateCommons(1, 2, 3, 4));
        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        var autoMerge = new AutoMerge();

        autoMerge.TryAdvance(organization, 10m, out MergePair pair);

        Assert.AreEqual(3, pair.FirstSquadId);
        Assert.AreEqual(4, pair.SecondSquadId);
        Assert.AreEqual(CommandFailure.None, organization.ReserveMerge(pair));
    }

    private static Squad[] CreateCommons(params int[] squadIds)
    {
        var squads = new Squad[squadIds.Length];

        for (int i = 0; i < squadIds.Length; i++)
        {
            squads[i] = new Squad(squadIds[i], AntKind.Carrier, AntGrade.Common);
        }

        return squads;
    }

    private static Organization CreateOrganization(int stageIndex, params Squad[] squads)
    {
        var snapshot = new ProgressSnapshot(
            new Money(100m),
            new Money(100m),
            squads.Length,
            squads,
            stageIndex);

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
