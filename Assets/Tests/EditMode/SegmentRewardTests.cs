using System;
using System.Collections.Generic;
using NUnit.Framework;

// 구간 보상 확정 스펙의 구간 나누기, 방침별 효과, 한 번만 지급, 단계 전환 초기화를 확인한다.
public class SegmentRewardTests
{
    private const int MelonStageIndex = 2;
    private const int CarStageIndex = 3;
    private const int EarthStageIndex = 4;
    private const decimal CarRequiredStrength = 80m;
    private const decimal EarthRequiredStrength = 139m;

    [Test]
    public void 수박에는_구간이_없어_진입_근력을_재지_않는다()
    {
        var segments = new SegmentReward();

        Assert.AreEqual(0, segments.Apply(MelonStageIndex, 41m, 42m));
        Assert.IsFalse(segments.IsStarted);
    }

    [Test]
    public void 자동차는_모자란_근력의_25퍼센트를_채우면_첫_바퀴가_들린다()
    {
        var segments = new SegmentReward();
        segments.Apply(CarStageIndex, 20m, CarRequiredStrength);

        Assert.AreEqual(0, segments.Apply(CarStageIndex, 34.9m, CarRequiredStrength));
        Assert.AreEqual(1, segments.Apply(CarStageIndex, 35m, CarRequiredStrength));
        Assert.AreEqual(20m, segments.StartStrength);
    }

    [Test]
    public void 균형은_홀수_구간에_수익_짝수_구간에_돌파를_준다()
    {
        var segments = new SegmentReward();
        segments.Apply(CarStageIndex, 20m, CarRequiredStrength);

        segments.Apply(CarStageIndex, 35m, CarRequiredStrength);
        Assert.AreEqual(SegmentEffect.Profit, segments.LastEffect);

        segments.Apply(CarStageIndex, 50m + segments.StrengthBonus, CarRequiredStrength);
        Assert.AreEqual(SegmentEffect.Breakthrough, segments.LastEffect);
        Assert.AreEqual(1, segments.ProfitCount);
        Assert.AreEqual(1, segments.BreakthroughCount);
    }

    [Test]
    public void 같은_근력으로_다시_불러도_효과는_한_번만_준다()
    {
        var segments = new SegmentReward();
        segments.Apply(CarStageIndex, 20m, CarRequiredStrength);
        segments.Apply(CarStageIndex, 35m, CarRequiredStrength);

        Assert.AreEqual(0, segments.Apply(CarStageIndex, 35m, CarRequiredStrength));
        Assert.AreEqual(1, segments.LiftedCount);
    }

    [Test]
    public void 돌파_효과로_다음_구간을_넘으면_같은_호출에서_이어_넘긴다()
    {
        var segments = new SegmentReward();
        segments.SetPolicy(HirePolicy.Breakthrough);
        segments.Apply(CarStageIndex, 0m, 8m);

        // 진입 0, 목표 8이면 구간은 2, 4, 6이다. 2를 채우면 돌파 +2로 4, 다시 +2로 6을 넘는다.
        Assert.AreEqual(3, segments.Apply(CarStageIndex, 2m, 8m));
        Assert.AreEqual(6m, segments.StrengthBonus);
    }

    [Test]
    public void 자동차의_효과는_세_번까지고_마지막_바퀴는_효과가_없다()
    {
        var segments = new SegmentReward();
        segments.Apply(CarStageIndex, 20m, CarRequiredStrength);

        segments.Apply(CarStageIndex, 200m, CarRequiredStrength);

        Assert.AreEqual(3, segments.LiftedCount);
    }

    [Test]
    public void 지구는_20_40_60_80퍼센트에_지원이_합류한다()
    {
        var segments = new SegmentReward();
        segments.SetPolicy(HirePolicy.Profit);
        segments.Apply(EarthStageIndex, 39m, EarthRequiredStrength);

        Assert.AreEqual(0, segments.Apply(EarthStageIndex, 58.9m, EarthRequiredStrength));
        Assert.AreEqual(1, segments.Apply(EarthStageIndex, 59m, EarthRequiredStrength));
        Assert.AreEqual(3, segments.Apply(EarthStageIndex, 119m, EarthRequiredStrength));
        Assert.AreEqual(4, segments.ProfitCount);
    }

    [Test]
    public void 진입_때_이미_목표_이상이면_모든_구간을_바로_넘는다()
    {
        var segments = new SegmentReward();

        Assert.AreEqual(3, segments.Apply(CarStageIndex, 90m, CarRequiredStrength));
    }

    [Test]
    public void 방침을_바꿔도_이미_받은_효과는_유지된다()
    {
        var segments = new SegmentReward();
        segments.Apply(CarStageIndex, 20m, CarRequiredStrength);
        segments.Apply(CarStageIndex, 35m, CarRequiredStrength);

        segments.SetPolicy(HirePolicy.Breakthrough);

        Assert.AreEqual(1, segments.ProfitCount);
        Assert.AreEqual(1.05m, segments.SaleMultiplier);
        Assert.AreEqual(SegmentEffect.Breakthrough, segments.CalculateNextEffect());
    }

    [Test]
    public void 수익_효과를_받으면_조각_판매액이_5퍼센트_늘어난다()
    {
        Organization organization = CreateCarOrganization(20);
        organization.Segments.Apply(CarStageIndex, organization.TotalStrength, organization.RequiredStrength);
        HireCarriers(organization, 15);

        organization.Segments.Apply(CarStageIndex, organization.TotalStrength, organization.RequiredStrength);
        organization.SettleOnce(1, 1, out Delivery delivery);

        Assert.AreEqual(8m * 1.05m, delivery.Amount.Amount);
    }

    [Test]
    public void 돌파_효과를_받으면_군단_근력이_2_늘어난다()
    {
        Organization organization = CreateCarOrganization(20);
        organization.Segments.SetPolicy(HirePolicy.Breakthrough);
        organization.Segments.Apply(CarStageIndex, organization.TotalStrength, organization.RequiredStrength);
        HireCarriers(organization, 15);

        organization.Segments.Apply(CarStageIndex, organization.TotalStrength, organization.RequiredStrength);

        Assert.AreEqual(37m, organization.TotalStrength);
    }

    [Test]
    public void 단계가_바뀌면_구간과_효과는_초기화하고_방침은_유지한다()
    {
        Organization organization = CreateCarOrganization(80);
        organization.Segments.Apply(CarStageIndex, organization.TotalStrength, organization.RequiredStrength);
        organization.Segments.SetPolicy(HirePolicy.Breakthrough);
        organization.Rally();
        organization.SellBodyOnce(out _);

        organization.AdvanceStage();

        Assert.IsFalse(organization.Segments.IsStarted);
        Assert.AreEqual(0, organization.Segments.LiftedCount);
        Assert.AreEqual(80m, organization.TotalStrength);
        Assert.AreEqual(HirePolicy.Breakthrough, organization.Segments.Policy);
    }

    [Test]
    public void 저장한_구간_진행으로_이어_가면_넘은_구간의_효과를_다시_받지_않는다()
    {
        Organization organization = CreateCarOrganization(35);
        organization.Segments.Apply(CarStageIndex, 20m, CarRequiredStrength);
        organization.Segments.Apply(CarStageIndex, organization.TotalStrength, organization.RequiredStrength);

        var restored = new Organization(CreateRules(), new FixedRandom(0), organization.CreateSnapshot());

        Assert.AreEqual(0, restored.Segments.Apply(CarStageIndex, restored.TotalStrength, restored.RequiredStrength));
        Assert.AreEqual(20m, restored.Segments.StartStrength);
        Assert.AreEqual(1, restored.Segments.ProfitCount);
    }

    private static Organization CreateCarOrganization(int squadCount)
    {
        var squads = new List<Squad>();

        for (int i = 1; i <= squadCount; i++)
        {
            squads.Add(new Squad(i, AntKind.Carrier, AntGrade.Common));
        }

        var snapshot = new ProgressSnapshot(new Money(1000000m), new Money(0m), squadCount, squads, CarStageIndex);

        return new Organization(CreateRules(), new FixedRandom(0), snapshot);
    }

    private static void HireCarriers(Organization organization, int count)
    {
        for (int i = 0; i < count; i++)
        {
            organization.Hire(AntKind.Carrier, out _);
        }
    }

    private static RunRules CreateRules()
    {
        var stages = new[]
        {
            new StageRule(1m, 3.25m, 5m, 50m),
            new StageRule(2m, 3.25m * 0.81m, 18m, 360m),
            new StageRule(4m, 3.25m * 0.81m * 0.81m, 42m, 1680m),
            new StageRule(8m, 3.25m * 0.81m * 0.81m * 0.81m, CarRequiredStrength, 6400m),
            new StageRule(16m, 3.25m * 0.81m * 0.81m * 0.81m * 0.81m, EarthRequiredStrength, 22240m),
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
