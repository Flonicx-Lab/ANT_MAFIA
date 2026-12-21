using System;
using System.Collections.Generic;
using NUnit.Framework;

// 수동 합성 확정 스펙의 조건, 수치, 성숙 시계, 복원, 굴 합류 대기를 확인한다.
public class ManualMergeTests
{
    private const int MelonStageIndex = 2;

    [TestCase(0)]
    [TestCase(1)]
    public void 수박_전_단계에서는_성숙한_두_조가_있어도_합성이_닫혀_있다(int stageIndex)
    {
        Organization organization = CreateOrganization(stageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common));

        Assert.IsFalse(organization.IsMergeUnlocked);
        Assert.IsFalse(organization.CanMerge);
        Assert.IsFalse(organization.TryFindMergeCandidate(out _));
        Assert.AreEqual(
            CommandFailure.MergeLocked,
            organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common)));
    }

    [Test]
    public void 수박에서_같은_종류와_등급의_성숙한_두_조가_있으면_후보를_찾는다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common));

        Assert.IsTrue(organization.CanMerge);
        Assert.IsTrue(organization.TryFindMergeCandidate(out MergePair pair));
        Assert.AreEqual(AntKind.Carrier, pair.Kind);
        Assert.AreEqual(AntGrade.Common, pair.CurrentGrade);
        Assert.AreEqual(AntGrade.Rare, pair.ResultGrade);
    }

    [Test]
    public void 등급이나_종류가_다른_조는_합칠_수_없다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Rare),
            new Squad(3, AntKind.Soldier, AntGrade.Common));

        Assert.IsFalse(organization.CanMerge);
        Assert.AreEqual(
            CommandFailure.InvalidMergePair,
            organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common)));
        Assert.AreEqual(
            CommandFailure.InvalidMergePair,
            organization.ReserveMerge(new MergePair(1, 3, AntKind.Carrier, AntGrade.Common)));
    }

    [Test]
    public void 전설이_상한이므로_전설_두_조는_합칠_수_없다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Legendary),
            new Squad(2, AntKind.Carrier, AntGrade.Legendary));

        Assert.IsFalse(organization.CanMerge);
        Assert.AreEqual(
            CommandFailure.InvalidMergePair,
            organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Legendary)));
    }

    [Test]
    public void 대기_중인_조는_중복_예약할_수_없다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common),
            new Squad(3, AntKind.Carrier, AntGrade.Common));
        organization.TryFindMergeCandidate(out MergePair firstPair);

        Assert.AreEqual(CommandFailure.None, organization.ReserveMerge(firstPair));
        Assert.AreEqual(CommandFailure.MergeAlreadyReserved, organization.ReserveMerge(firstPair));
        Assert.AreEqual(
            CommandFailure.MergeAlreadyReserved,
            organization.ReserveMerge(new MergePair(firstPair.FirstSquadId, 3, AntKind.Carrier, AntGrade.Common)));
        Assert.IsFalse(organization.CanMerge);
    }

    [Test]
    public void 예약하지_않은_쌍은_완료할_수_없다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common));

        Assert.AreEqual(CommandFailure.MergeNotReserved, organization.CompleteMerge(1, 2, out _));
        Assert.AreEqual(2, organization.SquadCount);
    }

    [Test]
    public void 합성하면_두_조가_한_단계_높은_한_조가_되고_직후_지급은_0이다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common));
        decimal balanceBefore = organization.Balance.Amount;
        decimal revenueBefore = organization.Revenue.Amount;
        int hireCountBefore = organization.CreateSnapshot().HireCount;

        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        CommandFailure failure = organization.CompleteMerge(1, 2, out int mergedSquadId);

        Assert.AreEqual(CommandFailure.None, failure);
        Assert.AreEqual(1, organization.SquadCount);
        Assert.AreEqual(AntGrade.Rare, organization.GetSquad(mergedSquadId).Grade);
        Assert.IsFalse(organization.GetSquad(mergedSquadId).IsMature);
        Assert.AreEqual(balanceBefore, organization.Balance.Amount);
        Assert.AreEqual(revenueBefore, organization.Revenue.Amount);
        Assert.AreEqual(hireCountBefore, organization.CreateSnapshot().HireCount);
    }

    [Test]
    public void 일반_운반개미_합성_직후_운반량은_1_8이고_30초_뒤_2_16이며_근력은_2에서_2_02로_오른다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common));

        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        organization.CompleteMerge(1, 2, out int mergedSquadId);

        // 수박 조각 단가는 4이므로 1.8 운반량은 7.2다. 근력은 두 조 합계 2를 유지한다.
        Assert.AreEqual(2m, organization.TotalStrength);
        organization.SettleOnce(100, mergedSquadId, out Delivery immatureDelivery);
        Assert.AreEqual(4m * 1.8m, immatureDelivery.Amount.Amount);

        Assert.IsFalse(organization.AdvanceGrowth(29m));
        Assert.AreEqual(2m, organization.TotalStrength);

        Assert.IsTrue(organization.AdvanceGrowth(1m));
        Assert.IsTrue(organization.GetSquad(mergedSquadId).IsMature);
        Assert.AreEqual(2.02m, organization.TotalStrength);

        // 성숙 뒤 2.16 운반량은 수박 기준 8.64다.
        organization.SettleOnce(101, mergedSquadId, out Delivery matureDelivery);
        Assert.AreEqual(4m * 2.16m, matureDelivery.Amount.Amount);
    }

    [Test]
    public void 성숙하지_않은_조는_합칠_수_없고_성숙_뒤에는_전설로_한_단계만_오른다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common),
            new Squad(3, AntKind.Carrier, AntGrade.Rare));

        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        organization.CompleteMerge(1, 2, out int rareId);

        Assert.IsFalse(organization.CanMerge);
        Assert.AreEqual(
            CommandFailure.InvalidMergePair,
            organization.ReserveMerge(new MergePair(rareId, 3, AntKind.Carrier, AntGrade.Rare)));

        organization.AdvanceGrowth(30m);

        Assert.IsTrue(organization.CanMerge);
        Assert.AreEqual(
            CommandFailure.None,
            organization.ReserveMerge(new MergePair(rareId, 3, AntKind.Carrier, AntGrade.Rare)));
        Assert.AreEqual(CommandFailure.None, organization.CompleteMerge(rareId, 3, out int legendaryId));
        Assert.AreEqual(AntGrade.Legendary, organization.GetSquad(legendaryId).Grade);
        Assert.AreEqual(4.04m, organization.TotalStrength);

        organization.AdvanceGrowth(30m);
        Assert.AreEqual(4.0804m, organization.TotalStrength);
    }

    [Test]
    public void 성장_시계는_카드_선택과_집결_중에_멈춘다()
    {
        var squads = new List<Squad>
        {
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common),
        };
        for (int i = 3; i <= 42; i++)
        {
            squads.Add(new Squad(i, AntKind.Carrier, AntGrade.Common));
        }

        Organization organization = CreateOrganization(MelonStageIndex, squads.ToArray());
        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        organization.CompleteMerge(1, 2, out int mergedId);

        organization.SetGrowthPaused(true);
        Assert.IsFalse(organization.AdvanceGrowth(60m));
        Assert.IsFalse(organization.GetSquad(mergedId).IsMature);

        organization.SetGrowthPaused(false);
        Assert.IsFalse(organization.AdvanceGrowth(10m));

        Assert.AreEqual(CommandFailure.None, organization.Rally());
        Assert.IsFalse(organization.AdvanceGrowth(60m));
        Assert.IsFalse(organization.GetSquad(mergedId).IsMature);
    }

    [Test]
    public void 합성_결과를_복원하면_높아진_등급과_성숙_상태로_열린다()
    {
        Organization organization = CreateOrganization(MelonStageIndex,
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Common));
        organization.ReserveMerge(new MergePair(1, 2, AntKind.Carrier, AntGrade.Common));
        organization.CompleteMerge(1, 2, out int mergedId);

        ProgressSnapshot snapshot = organization.CreateSnapshot();
        var restored = new Organization(CreateRules(), new FixedRandom(0), snapshot);

        Assert.AreEqual(1, restored.SquadCount);
        Assert.AreEqual(AntGrade.Rare, restored.GetSquad(mergedId).Grade);
        Assert.IsTrue(restored.GetSquad(mergedId).IsMature);
        Assert.AreEqual(2.02m, restored.TotalStrength);

        restored.SettleOnce(200, mergedId, out Delivery delivery);
        Assert.AreEqual(4m * 2.16m, delivery.Amount.Amount);
    }

    [Test]
    public void 굴_합류_대기열은_두_조가_모두_도착해야_합류_완료를_알린다()
    {
        var queue = new MergeQueue();
        var pair = new MergePair(1, 2, AntKind.Carrier, AntGrade.Common);
        queue.Enqueue(pair);

        Assert.IsFalse(queue.TryArriveAtBurrow(1, out _));
        Assert.IsTrue(queue.IsWaitingAtBurrow(1));
        Assert.IsFalse(queue.IsWaitingAtBurrow(2));

        Assert.IsTrue(queue.TryArriveAtBurrow(2, out MergePair readyPair));
        Assert.AreEqual(1, readyPair.FirstSquadId);
        Assert.AreEqual(2, readyPair.SecondSquadId);

        queue.ClearWaiting(readyPair);
        Assert.IsFalse(queue.IsWaitingAtBurrow(1));
        Assert.IsFalse(queue.IsWaitingAtBurrow(2));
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
