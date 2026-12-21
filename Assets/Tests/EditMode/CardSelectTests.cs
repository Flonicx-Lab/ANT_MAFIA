using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

// 카드 선택이 스펙 결정 표대로 나오고, 한 번만 반영되고, 정해진 곳에만 쓰이는지 확인한다.
public class CardSelectTests
{
    private const int BulkContractIndex = 0;
    private const int MightIndex = 1;
    private const int GoldenLoadIndex = 2;

    [Test]
    public void 단계가_넘어가면_능력이_다른_카드_세_장이_나온다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 5);

        AdvanceStage(organization);

        Assert.AreEqual(3, organization.PendingCards.Count);
        Assert.AreEqual(3, organization.PendingCards.Select(card => card.Ability).Distinct().Count());
    }

    [Test]
    public void 단계가_넘어가기_전에는_카드가_없다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 5);

        organization.Rally();
        organization.SellBodyOnce(out _);

        Assert.AreEqual(0, organization.PendingCards.Count);
    }

    [Test]
    public void 마지막_단계의_본체를_팔아도_카드가_나오지_않는다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 139, 4);
        organization.Rally();
        organization.SellBodyOnce(out _);

        CommandFailure failure = organization.AdvanceStage();

        Assert.AreEqual(CommandFailure.FinalStage, failure);
        Assert.AreEqual(0, organization.PendingCards.Count);
    }

    [Test]
    public void 카드마다_등급을_따로_추첨한다()
    {
        Organization organization = CreateOrganization(new SequenceRandom(0, 70, 99), 5);

        AdvanceStage(organization);

        Assert.AreEqual(AntGrade.Common, organization.PendingCards[0].Grade);
        Assert.AreEqual(AntGrade.Rare, organization.PendingCards[1].Grade);
        Assert.AreEqual(AntGrade.Legendary, organization.PendingCards[2].Grade);
    }

    [TestCase(0, AntGrade.Common)]
    [TestCase(64, AntGrade.Common)]
    [TestCase(65, AntGrade.Rare)]
    [TestCase(94, AntGrade.Rare)]
    [TestCase(95, AntGrade.Legendary)]
    [TestCase(99, AntGrade.Legendary)]
    public void 등급_추첨은_일반_65_희귀_30_전설_5_경계를_따른다(int percentRoll, AntGrade expected)
    {
        Organization organization = CreateOrganization(new FixedRandom(percentRoll), 5);

        AdvanceStage(organization);

        Assert.AreEqual(expected, organization.PendingCards[0].Grade);
    }

    [TestCase(AntGrade.Common, 0.05, 0.025, 0.05)]
    [TestCase(AntGrade.Rare, 0.10, 0.05, 0.10)]
    [TestCase(AntGrade.Legendary, 0.20, 0.10, 0.20)]
    public void 능력_값은_등급별_표를_따른다(AntGrade grade, double contract, double might, double golden)
    {
        Assert.AreEqual((decimal)contract, new Card(CardAbility.BulkContract, grade).Rate);
        Assert.AreEqual((decimal)might, new Card(CardAbility.Might, grade).Rate);
        Assert.AreEqual((decimal)golden, new Card(CardAbility.GoldenLoad, grade).Rate);
    }

    [Test]
    public void 카드를_고르면_뜬_카드가_사라진다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 5);
        AdvanceStage(organization);

        CommandFailure failure = organization.PickCard(MightIndex);

        Assert.AreEqual(CommandFailure.None, failure);
        Assert.AreEqual(0, organization.PendingCards.Count);
    }

    [Test]
    public void 카드를_두_번_골라도_효과는_한_번만_반영된다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 18);
        AdvanceStage(organization);
        organization.PickCard(MightIndex);
        decimal strengthAfterFirst = organization.TotalStrength;

        CommandFailure failure = organization.PickCard(MightIndex);

        Assert.AreEqual(CommandFailure.NoCardOffer, failure);
        Assert.AreEqual(18m * 1.025m, strengthAfterFirst);
        Assert.AreEqual(strengthAfterFirst, organization.TotalStrength);
        Assert.AreEqual(1, organization.CreateSnapshot().Cards.Count);
    }

    [TestCase(-1)]
    [TestCase(3)]
    public void 뜨지_않은_번호를_고르면_거절하고_카드는_그대로다(int index)
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 5);
        AdvanceStage(organization);

        CommandFailure failure = organization.PickCard(index);

        Assert.AreEqual(CommandFailure.CardNotOffered, failure);
        Assert.AreEqual(3, organization.PendingCards.Count);
    }

    [Test]
    public void 한_번_고른_능력은_다시_나오지_않고_남은_만큼만_나온다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 18);
        AdvanceStage(organization);
        organization.PickCard(MightIndex);

        AdvanceStage(organization);

        Assert.AreEqual(2, organization.PendingCards.Count);
        Assert.IsFalse(organization.PendingCards.Any(card => card.Ability == CardAbility.Might));
    }

    [Test]
    public void 능력을_모두_골랐으면_카드_없이_이어_간다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 80);

        for (int i = 0; i < 3; i++)
        {
            AdvanceStage(organization);
            organization.PickCard(0);
        }

        AdvanceStage(organization);

        Assert.AreEqual(4, organization.StageIndex);
        Assert.AreEqual(0, organization.PendingCards.Count);
        Assert.AreEqual(CommandFailure.NoCardOffer, organization.PickCard(0));
    }

    [TestCase(0, 2.1)]
    [TestCase(65, 2.2)]
    [TestCase(95, 2.4)]
    public void 단체_계약은_조각_판매액을_등급_비율만큼_올린다(int gradeRoll, double expected)
    {
        Organization organization = CreateOrganization(new FixedRandom(gradeRoll), 18);
        AdvanceStage(organization);
        organization.PickCard(BulkContractIndex);

        organization.SettleOnce(1000, 1, out Delivery delivery);

        Assert.AreEqual((decimal)expected, delivery.Amount.Amount);
    }

    [Test]
    public void 단체_계약은_본체_판매액을_바꾸지_않는다()
    {
        Organization organization = CreateOrganization(new FixedRandom(95), 18);
        AdvanceStage(organization);
        organization.PickCard(BulkContractIndex);
        organization.Rally();

        organization.SellBodyOnce(out Delivery delivery);

        Assert.AreEqual(360m, delivery.Amount.Amount);
    }

    [TestCase(0, 18.45)]
    [TestCase(65, 18.9)]
    [TestCase(95, 19.8)]
    public void 괴력은_군단_근력_합계를_등급_비율만큼_올린다(int gradeRoll, double expected)
    {
        Organization organization = CreateOrganization(new FixedRandom(gradeRoll), 18);
        AdvanceStage(organization);

        organization.PickCard(MightIndex);

        Assert.AreEqual((decimal)expected, organization.TotalStrength);
    }

    [Test]
    public void 괴력이_올린_근력으로_집결_기준을_채운다()
    {
        Organization organization = CreateOrganization(new FixedRandom(95), 17);
        AdvanceStage(organization);
        Assert.IsFalse(organization.CanRally);

        organization.PickCard(MightIndex);

        Assert.IsTrue(organization.CanRally);
    }

    [TestCase(0, 4, 4.0)]
    [TestCase(0, 5, 2.0)]
    [TestCase(65, 9, 4.0)]
    [TestCase(65, 10, 2.0)]
    [TestCase(95, 19, 4.0)]
    [TestCase(95, 20, 2.0)]
    public void 황금_짐은_등급_확률로_조각값을_2배로_만든다(int gradeRoll, int settleRoll, double expected)
    {
        Organization organization = CreateOrganization(new SequenceRandom(gradeRoll, gradeRoll, gradeRoll, settleRoll), 18);
        AdvanceStage(organization);
        organization.PickCard(GoldenLoadIndex);

        organization.SettleOnce(1000, 1, out Delivery delivery);

        Assert.AreEqual((decimal)expected, delivery.Amount.Amount);
    }

    [Test]
    public void 고른_카드는_저장에_담기고_복원해도_효과가_남는다()
    {
        Organization organization = CreateOrganization(new FixedRandom(65), 18);
        AdvanceStage(organization);
        organization.PickCard(MightIndex);

        ProgressSnapshot snapshot = organization.CreateSnapshot();
        var restored = new Organization(CreateRules(), new FixedRandom(0), snapshot);

        Assert.AreEqual(1, snapshot.Cards.Count);
        Assert.AreEqual(CardAbility.Might, snapshot.Cards[0].Ability);
        Assert.AreEqual(AntGrade.Rare, snapshot.Cards[0].Grade);
        Assert.AreEqual(organization.TotalStrength, restored.TotalStrength);
        Assert.AreEqual(0, restored.PendingCards.Count);
    }

    [Test]
    public void 복원한_뒤에도_고른_능력은_다시_나오지_않는다()
    {
        Organization organization = CreateOrganization(new FixedRandom(0), 18);
        AdvanceStage(organization);
        organization.PickCard(GoldenLoadIndex);
        var restored = new Organization(CreateRules(), new FixedRandom(0), organization.CreateSnapshot());

        AdvanceStage(restored);

        Assert.AreEqual(2, restored.PendingCards.Count);
        Assert.IsFalse(restored.PendingCards.Any(card => card.Ability == CardAbility.GoldenLoad));
    }

    [Test]
    public void 같은_능력이_겹친_저장으로는_복원하지_못한다()
    {
        var cards = new[] { new Card(CardAbility.Might, AntGrade.Common), new Card(CardAbility.Might, AntGrade.Rare) };
        var snapshot = new ProgressSnapshot(new Money(1m), new Money(1m), 1, CreateSquads(1), 0, cards);

        Assert.Throws<InvalidDataException>(() => new Organization(CreateRules(), new FixedRandom(0), snapshot));
    }

    [TestCase(CardAbility.None)]
    [TestCase((CardAbility)99)]
    public void 쓸_수_없는_능력으로는_카드를_만들지_못한다(CardAbility ability)
    {
        Assert.Throws<ArgumentException>(() => new Card(ability, AntGrade.Common));
    }

    // 본체를 팔 수 있는 근력의 조를 가진 채 막 시작한 판을 만든다.
    private static Organization CreateOrganization(Random random, int squadCount, int stageIndex = 0)
    {
        var snapshot = new ProgressSnapshot(new Money(0m), new Money(0m), squadCount, CreateSquads(squadCount), stageIndex);

        return new Organization(CreateRules(), random, snapshot);
    }

    private static void AdvanceStage(Organization organization)
    {
        Assert.AreEqual(CommandFailure.None, organization.Rally());
        organization.SellBodyOnce(out _);
        Assert.AreEqual(CommandFailure.None, organization.AdvanceStage());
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

    // 정해 둔 수만 돌려줘 등급과 확률을 고정한다.
    private class FixedRandom : Random
    {
        private readonly int _roll;

        public FixedRandom(int roll)
        {
            _roll = roll;
        }

        public override int Next(int maxValue) => _roll;
    }

    // 부를 때마다 정해 둔 수를 차례로 돌려줘 카드마다 다른 추첨을 만든다.
    private class SequenceRandom : Random
    {
        private readonly int[] _rolls;
        private int _next;

        public SequenceRandom(params int[] rolls)
        {
            _rolls = rolls;
        }

        public override int Next(int maxValue) => _rolls[_next++];
    }
}
