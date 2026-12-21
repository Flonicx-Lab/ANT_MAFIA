using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// 정산과 영입이 기획서 v1.7의 돈 규칙을 지키는지 확인한다.
public class OrganizationTests
{
    private const int FirstSquadId = 1;

    [Test]
    public void 시작하면_돈_없이_무료_운반개미_한_조가_있다()
    {
        Organization organization = CreateOrganization(0);

        Assert.AreEqual(0m, organization.Balance.Amount);
        Assert.AreEqual(1, organization.SquadCount);
        Assert.AreEqual(AntKind.Carrier, organization.GetSquad(FirstSquadId).Kind);
        Assert.AreEqual(AntGrade.Common, organization.GetSquad(FirstSquadId).Grade);
    }

    [Test]
    public void 처음_온_짐이면_금액을_잔액과_매출에_더한다()
    {
        Organization organization = CreateOrganization(0);

        CommandFailure failure = organization.SettleOnce(1, FirstSquadId, out Delivery delivery);

        Assert.AreEqual(CommandFailure.None, failure);
        Assert.AreEqual(1m, delivery.Amount.Amount);
        Assert.AreEqual(1m, delivery.Balance.Amount);
        Assert.AreEqual(1m, organization.Balance.Amount);
        Assert.AreEqual(1m, organization.Revenue.Amount);
    }

    [Test]
    public void 같은_짐을_두_번_정산하면_한_번만_지급한다()
    {
        Organization organization = CreateOrganization(0);
        organization.SettleOnce(1, FirstSquadId, out _);

        CommandFailure failure = organization.SettleOnce(1, FirstSquadId, out _);

        Assert.AreEqual(CommandFailure.AlreadySettled, failure);
        Assert.AreEqual(1m, organization.Balance.Amount);
        Assert.AreEqual(1m, organization.Revenue.Amount);
    }

    [Test]
    public void 없는_조의_짐이면_예외가_나고_그_짐은_정산되지_않는다()
    {
        Organization organization = CreateOrganization(0);

        Assert.Throws<KeyNotFoundException>(() => organization.SettleOnce(1, 99, out _));

        Assert.AreEqual(CommandFailure.None, organization.SettleOnce(1, FirstSquadId, out _));
    }

    [Test]
    public void 다섯을_벌어_첫_영입을_하면_0_75가_남고_매출은_줄지_않는다()
    {
        Organization organization = CreateOrganization(0);
        Earn(organization, 5);

        CommandFailure failure = organization.Hire(AntKind.Carrier, out Recruitment recruitment);

        Assert.AreEqual(CommandFailure.None, failure);
        Assert.AreEqual(4.25m, recruitment.Cost.Amount);
        Assert.AreEqual(0.75m, organization.Balance.Amount);
        Assert.AreEqual(5m, organization.Revenue.Amount);
        Assert.AreEqual(2, organization.SquadCount);
        Assert.AreEqual(recruitment.SquadId, organization.GetSquad(recruitment.SquadId).Id);
    }

    [Test]
    public void 잔액이_모자라면_잔액과_명단이_그대로다()
    {
        Organization organization = CreateOrganization(0);
        Earn(organization, 4);

        CommandFailure failure = organization.Hire(AntKind.Carrier, out _);

        Assert.AreEqual(CommandFailure.InsufficientBalance, failure);
        Assert.AreEqual(4m, organization.Balance.Amount);
        Assert.AreEqual(1, organization.SquadCount);
    }

    [Test]
    public void 영입할수록_영입가가_오른다()
    {
        Organization organization = CreateOrganization(0);
        Earn(organization, 100);
        var costs = new List<decimal>();

        for (int i = 0; i < 4; i++)
        {
            organization.Hire(AntKind.Carrier, out Recruitment recruitment);
            costs.Add(recruitment.Cost.Amount);
        }

        CollectionAssert.AreEqual(new[] { 4.25m, 7.5m, 10.75m, 14m }, costs);
    }

    [Test]
    public void 장수개미의_짐은_0_75를_지급한다()
    {
        Organization organization = CreateOrganization(0);
        Earn(organization, 5);
        organization.Hire(AntKind.Soldier, out Recruitment recruitment);

        organization.SettleOnce(100, recruitment.SquadId, out Delivery delivery);

        Assert.AreEqual(0.75m, delivery.Amount.Amount);
        Assert.AreEqual(1.5m, delivery.Balance.Amount);
    }

    [TestCase(93, AntGrade.Common, 1.0)]
    [TestCase(94, AntGrade.Rare, 2.16)]
    [TestCase(98, AntGrade.Rare, 2.16)]
    [TestCase(99, AntGrade.Legendary, 4.6656)]
    public void 뽑은_수에_따라_등급과_정산액이_정해진다(int percentRoll, AntGrade grade, double amount)
    {
        Organization organization = CreateOrganization(percentRoll);
        Earn(organization, 5);
        organization.Hire(AntKind.Carrier, out Recruitment recruitment);

        organization.SettleOnce(100, recruitment.SquadId, out Delivery delivery);

        Assert.AreEqual(grade, organization.GetSquad(recruitment.SquadId).Grade);
        Assert.AreEqual((decimal)amount, delivery.Amount.Amount);
    }

    [Test]
    public void 지구에서는_조각_단가와_완만해진_상승폭으로_영입가를_계산한다()
    {
        Money cost = CreateRules().CalculateHireCost(4, 10);

        // 16 × (1 + 3.25 × 0.81^4 × 10)
        Assert.AreEqual(239.8429492m, cost.Amount);
    }

    [Test]
    public void 시작하면_총근력은_무료_운반개미의_1이다()
    {
        Organization organization = CreateOrganization(0);

        Assert.AreEqual(1m, organization.TotalStrength);
        Assert.AreEqual(5m, organization.RequiredStrength);
    }

    [TestCase(0, AntKind.Carrier, 1.0)]
    [TestCase(0, AntKind.Soldier, 1.30)]
    [TestCase(94, AntKind.Carrier, 2.02)]
    [TestCase(99, AntKind.Carrier, 4.0804)]
    public void 영입한_개미의_근력은_종류와_등급을_곱해_총근력에_더한다(int percentRoll, AntKind kind, double strength)
    {
        Organization organization = CreateOrganization(percentRoll);
        Earn(organization, 5);

        organization.Hire(kind, out _);

        Assert.AreEqual(1m + (decimal)strength, organization.TotalStrength);
    }

    [Test]
    public void 총근력이_모자라면_집결을_거절하고_집결하지_않은_채로_둔다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 3);

        CommandFailure failure = organization.Rally();

        Assert.AreEqual(CommandFailure.InsufficientStrength, failure);
        Assert.IsFalse(organization.CanRally);
        Assert.IsFalse(organization.IsRallied);
    }

    [Test]
    public void 총근력이_필요_근력과_같으면_집결한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);

        Assert.IsTrue(organization.CanRally);
        Assert.AreEqual(CommandFailure.None, organization.Rally());
        Assert.IsTrue(organization.IsRallied);
    }

    [Test]
    public void 전설_개미_하나로_근력이_채워지면_집결한다()
    {
        Organization organization = CreateOrganization(99);
        HireCarriers(organization, 1);

        // 1 + 4.0804 = 5.0804
        Assert.AreEqual(CommandFailure.None, organization.Rally());
    }

    [Test]
    public void 이미_집결했으면_다시_집결하지_못한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();

        CommandFailure failure = organization.Rally();

        Assert.AreEqual(CommandFailure.AlreadyRallied, failure);
        Assert.IsFalse(organization.CanRally);
    }

    [Test]
    public void 집결한_뒤에는_영입을_거절하고_잔액과_명단이_그대로다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        Earn(organization, 100, 1000);
        decimal balance = organization.Balance.Amount;

        CommandFailure failure = organization.Hire(AntKind.Carrier, out _);

        Assert.AreEqual(CommandFailure.RallyInProgress, failure);
        Assert.AreEqual(balance, organization.Balance.Amount);
        Assert.AreEqual(5, organization.SquadCount);
    }

    [Test]
    public void 집결한_뒤에도_남은_짐은_한_번_정산한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        decimal balance = organization.Balance.Amount;

        CommandFailure first = organization.SettleOnce(500, FirstSquadId, out _);
        CommandFailure second = organization.SettleOnce(500, FirstSquadId, out _);

        Assert.AreEqual(CommandFailure.None, first);
        Assert.AreEqual(CommandFailure.AlreadySettled, second);
        Assert.AreEqual(balance + 1m, organization.Balance.Amount);
    }

    [Test]
    public void 저장용_스냅샷은_잔액과_매출과_영입수와_조_목록을_담는다()
    {
        Organization organization = CreateOrganization(0);
        for (int cargoId = 1; cargoId <= 5; cargoId++)
        {
            organization.SettleOnce(cargoId, FirstSquadId, out _);
        }

        organization.Hire(AntKind.Carrier, out _);
        ProgressSnapshot snapshot = organization.CreateSnapshot();

        Assert.AreEqual(0.75m, snapshot.Balance.Amount);
        Assert.AreEqual(5m, snapshot.Revenue.Amount);
        Assert.AreEqual(2, snapshot.HireCount);
        Assert.AreEqual(2, snapshot.Squads.Count);
    }

    [Test]
    public void 도움_납품이_세_건_모이기_전에는_길게_누르기가_닫혀_있다()
    {
        Organization organization = CreateOrganization(0);

        SettleAssisted(organization, 1);
        SettleAssisted(organization, 2);

        Assert.AreEqual(2, organization.AssistedDeliveryCount);
        Assert.IsFalse(organization.CanHoldCommand);
    }

    [Test]
    public void 도움_납품이_세_건_모이면_길게_누르기가_열린다()
    {
        Organization organization = CreateOrganization(0);

        SettleAssisted(organization, 1);
        SettleAssisted(organization, 2);
        SettleAssisted(organization, 3);

        Assert.IsTrue(organization.CanHoldCommand);
    }

    [Test]
    public void 도움_없이_도착한_납품은_도움_횟수에_세지_않는다()
    {
        Organization organization = CreateOrganization(0);

        organization.SettleOnce(1, FirstSquadId, out _);

        Assert.AreEqual(0, organization.AssistedDeliveryCount);
    }

    [Test]
    public void 같은_짐을_도움_받아도_두_번_세지_않는다()
    {
        Organization organization = CreateOrganization(0);
        organization.MarkAssisted(1);
        organization.MarkAssisted(1);

        organization.SettleOnce(1, FirstSquadId, out _);
        organization.SettleOnce(1, FirstSquadId, out _);

        Assert.AreEqual(1, organization.AssistedDeliveryCount);
    }

    [Test]
    public void 이미_정산된_짐에_뒤늦게_도움을_표시해도_세지_않는다()
    {
        Organization organization = CreateOrganization(0);
        organization.SettleOnce(1, FirstSquadId, out _);

        organization.MarkAssisted(1);
        organization.SettleOnce(1, FirstSquadId, out _);

        Assert.AreEqual(0, organization.AssistedDeliveryCount);
    }

    [Test]
    public void 도움_횟수는_세_건을_넘지_않는다()
    {
        Organization organization = CreateOrganization(0);

        for (int cargoId = 1; cargoId <= 5; cargoId++)
        {
            SettleAssisted(organization, cargoId);
        }

        Assert.AreEqual(3, organization.AssistedDeliveryCount);
    }

    [Test]
    public void 저장된_진행에서_이어_가면_잔액과_영입가와_다음_조_번호가_이어진다()
    {
        var squads = new List<Squad>
        {
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Rare),
        };
        var snapshot = new ProgressSnapshot(new Money(10m), new Money(9m), 2, squads);
        var organization = new Organization(CreateRules(), new FixedRandom(0), snapshot);

        organization.Hire(AntKind.Carrier, out Recruitment recruitment);

        Assert.AreEqual(3, recruitment.SquadId);
        Assert.AreEqual(7.5m, recruitment.Cost.Amount);
        Assert.AreEqual(2.5m, organization.Balance.Amount);
        Assert.AreEqual(9m, organization.Revenue.Amount);
        Assert.AreEqual(AntGrade.Rare, organization.GetSquad(2).Grade);
    }

    [Test]
    public void 저장된_진행에서_이어_가면_조들의_근력이_다시_합쳐진다()
    {
        var squads = new List<Squad>
        {
            new Squad(1, AntKind.Carrier, AntGrade.Common),
            new Squad(2, AntKind.Carrier, AntGrade.Rare),
        };
        var snapshot = new ProgressSnapshot(new Money(10m), new Money(9m), 2, squads);

        var organization = new Organization(CreateRules(), new FixedRandom(0), snapshot);

        Assert.AreEqual(3.02m, organization.TotalStrength);
    }

    [Test]
    public void 집결한_뒤_본체를_팔면_단계_판매액을_잔액과_매출에_더한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        decimal balanceBefore = organization.Balance.Amount;

        CommandFailure failure = organization.SellBodyOnce(out Delivery delivery);

        Assert.AreEqual(CommandFailure.None, failure);
        Assert.AreEqual(50m, delivery.Amount.Amount);
        Assert.AreEqual(balanceBefore + 50m, organization.Balance.Amount);
        Assert.AreEqual(balanceBefore + 50m, delivery.Balance.Amount);
        Assert.AreEqual(100m + 50m, organization.Revenue.Amount);
        Assert.IsTrue(organization.IsBodySold);
    }

    [Test]
    public void 본체를_두_번_팔면_한_번만_지급한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);
        decimal balanceAfterFirst = organization.Balance.Amount;

        CommandFailure failure = organization.SellBodyOnce(out Delivery delivery);

        Assert.AreEqual(CommandFailure.BodyAlreadySold, failure);
        Assert.AreEqual(balanceAfterFirst, organization.Balance.Amount);
        Assert.AreEqual(0m, delivery.Amount.Amount);
    }

    [Test]
    public void 집결하지_않았으면_본체를_팔지_못한다()
    {
        Organization organization = CreateOrganization(0);
        decimal balanceBefore = organization.Balance.Amount;

        CommandFailure failure = organization.SellBodyOnce(out _);

        Assert.AreEqual(CommandFailure.NotRallied, failure);
        Assert.AreEqual(balanceBefore, organization.Balance.Amount);
        Assert.IsFalse(organization.IsBodySold);
    }

    [Test]
    public void 본체를_판_뒤_전환하면_다음_단계가_되고_집결과_판매_상태가_풀린다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);

        CommandFailure failure = organization.AdvanceStage();

        Assert.AreEqual(CommandFailure.None, failure);
        Assert.AreEqual(1, organization.StageIndex);
        Assert.IsFalse(organization.IsRallied);
        Assert.IsFalse(organization.IsBodySold);
    }

    [Test]
    public void 전환해도_잔액과_매출과_조와_영입_횟수와_도움_납품은_그대로다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        SettleAssisted(organization, 1);
        organization.Rally();
        organization.SellBodyOnce(out _);
        ProgressSnapshot before = organization.CreateSnapshot();
        decimal strengthBefore = organization.TotalStrength;
        int assistedBefore = organization.AssistedDeliveryCount;

        organization.AdvanceStage();
        ProgressSnapshot after = organization.CreateSnapshot();

        Assert.AreEqual(before.Balance.Amount, after.Balance.Amount);
        Assert.AreEqual(before.Revenue.Amount, after.Revenue.Amount);
        Assert.AreEqual(before.HireCount, after.HireCount);
        Assert.AreEqual(before.Squads.Count, after.Squads.Count);
        Assert.AreEqual(strengthBefore, organization.TotalStrength);
        Assert.AreEqual(assistedBefore, organization.AssistedDeliveryCount);
    }

    [Test]
    public void 전환하면_근력_기준과_영입가와_짐_단가가_새_단계_값으로_바뀐다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);
        organization.AdvanceStage();

        Assert.AreEqual(18m, organization.RequiredStrength);
        Assert.AreEqual(2m * (1 + (3.25m * 0.81m * 5)), organization.HireCost.Amount);

        organization.SettleOnce(1000, FirstSquadId, out Delivery delivery);

        Assert.AreEqual(2m, delivery.Amount.Amount);
    }

    [Test]
    public void 전환한_뒤에는_새_단계에서_다시_집결과_판매를_한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);
        organization.AdvanceStage();

        Assert.IsFalse(organization.CanRally);
        Assert.AreEqual(CommandFailure.NotRallied, organization.SellBodyOnce(out _));

        Earn(organization, 1000, -1000);
        for (int i = 0; i < 13; i++)
        {
            organization.Hire(AntKind.Carrier, out _);
        }

        Assert.AreEqual(CommandFailure.None, organization.Rally());
        Assert.AreEqual(CommandFailure.None, organization.SellBodyOnce(out Delivery delivery));
        Assert.AreEqual(360m, delivery.Amount.Amount);
    }

    [Test]
    public void 본체를_팔기_전에는_전환하지_못한다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();

        CommandFailure failure = organization.AdvanceStage();

        Assert.AreEqual(CommandFailure.BodyNotSold, failure);
        Assert.AreEqual(0, organization.StageIndex);
        Assert.IsTrue(organization.IsRallied);
    }

    [Test]
    public void 전환을_두_번_불러도_한_단계만_넘어간다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);
        organization.AdvanceStage();

        CommandFailure failure = organization.AdvanceStage();

        Assert.AreEqual(CommandFailure.BodyNotSold, failure);
        Assert.AreEqual(1, organization.StageIndex);
    }

    [Test]
    public void 마지막_단계의_본체를_팔아도_전환하지_않고_멈춘다()
    {
        var snapshot = new ProgressSnapshot(new Money(500m), new Money(500m), 139, CreateSquads(139), 4);
        var organization = new Organization(CreateRules(), new FixedRandom(0), snapshot);
        organization.Rally();
        organization.SellBodyOnce(out _);

        CommandFailure failure = organization.AdvanceStage();

        Assert.AreEqual(CommandFailure.FinalStage, failure);
        Assert.AreEqual(4, organization.StageIndex);
        Assert.IsTrue(organization.IsFinalStage);
        Assert.IsTrue(organization.IsRallied);
        Assert.IsTrue(organization.IsBodySold);
    }

    [Test]
    public void 스냅샷에_단계_번호가_담기고_그_단계로_복원된다()
    {
        Organization organization = CreateOrganization(0);
        HireCarriers(organization, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);
        organization.AdvanceStage();

        ProgressSnapshot snapshot = organization.CreateSnapshot();
        var restored = new Organization(CreateRules(), new FixedRandom(0), snapshot);

        Assert.AreEqual(1, snapshot.StageIndex);
        Assert.AreEqual(1, restored.StageIndex);
        Assert.IsFalse(restored.IsRallied);
        Assert.AreEqual(18m, restored.RequiredStrength);
    }

    [TestCase(-1)]
    [TestCase(5)]
    public void 기획표에_없는_단계_번호로는_복원하지_못한다(int stageIndex)
    {
        var snapshot = new ProgressSnapshot(new Money(1m), new Money(1m), 1, CreateSquads(1), stageIndex);

        Assert.Throws<InvalidDataException>(() => new Organization(CreateRules(), new FixedRandom(0), snapshot));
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

    private static void SettleAssisted(Organization organization, int cargoId)
    {
        organization.MarkAssisted(cargoId);
        organization.SettleOnce(cargoId, FirstSquadId, out _);
    }

    private static Organization CreateOrganization(int percentRoll) =>
        new Organization(CreateRules(), new FixedRandom(percentRoll));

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

    // 첫 운반개미가 각설탕 조각을 나르므로 짐 하나가 1이다.
    private static void Earn(Organization organization, int amount, int firstCargoId = -1)
    {
        for (int i = 0; i < amount; i++)
        {
            organization.SettleOnce(firstCargoId - i, FirstSquadId, out _);
        }
    }

    // 영입가가 오르므로 넉넉히 벌어 둔 뒤 운반개미를 영입한다.
    private static void HireCarriers(Organization organization, int count)
    {
        Earn(organization, 100);

        for (int i = 0; i < count; i++)
        {
            organization.Hire(AntKind.Carrier, out _);
        }
    }

    // 정해 둔 수만 돌려줘 등급을 고정한다.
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
