using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 장물을 드는 도중에도 총공격이 먼저이고, 들던 장물이 줄지 않고 제자리로 돌아오는지 확인한다.
public class AttackWhileLiftingTests
{
    private const double StepSeconds = 0.05d;
    private const int AntCount = 30;

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
    }

    [TestCase(LootKind.Donut)]
    [TestCase(LootKind.Moon)]
    public void 박자를_맞추는_중에_총공격하면_바로_싸우고_장물은_그대로_남는다(LootKind kind)
    {
        HeistManager heist = CreateGame(kind);
        Loot loot = StartBeat(heist);
        heist.Lift.AdvanceBeat(false);
        Run(heist, 0.5d);
        int pieces = loot.RemainingPieces;
        decimal money = heist.CreateSnapshot().GroundMoney.Amount;

        Assert.IsTrue(heist.Ant.Ants.Any(ant => ant.State == AntState.Lifting));
        Assert.AreEqual(HeistFailure.None, heist.Zone.AttackOwner());

        Assert.IsTrue(heist.Ant.Ants.All(ant => ant.State == AntState.Fighting && ant.LiftedLoot == null));
        Assert.IsNull(heist.Lift.BeatLoot);
        AssertIsPutDown(heist, loot, pieces, money);
    }

    [Test]
    public void 저절로_드는_중에_총공격해도_장물은_그대로_남는다()
    {
        HeistManager heist = CreateGame(LootKind.Donut, LootKind.Donut);
        Loot loot = heist.Loot.Loots.Single(other => other.Kind == LootKind.Donut);

        while (!loot.IsBeingLifted)
        {
            heist.Advance(StepSeconds);
        }

        Run(heist, 1d);
        int pieces = loot.RemainingPieces;
        decimal money = heist.CreateSnapshot().GroundMoney.Amount;

        Assert.IsFalse(loot.IsBeatLift);
        Assert.AreEqual(HeistFailure.None, heist.Zone.AttackOwner());

        AssertIsPutDown(heist, loot, pieces, money);
    }

    [Test]
    public void 힘_계산에_들던_개미도_들어간다()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        int strength = heist.Zone.War.CrewStrength;

        StartBeat(heist);

        Assert.AreEqual(AntCount, strength);
        Assert.AreEqual(strength, heist.Zone.War.CrewStrength);
        Assert.AreEqual(HeistFailure.None, heist.Zone.CheckAttack());
    }

    [Test]
    public void 싸우는_동안에는_새로_산_개미도_들지_않고_싸움이_끝나면_다시_눌러_든다()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        Loot loot = StartBeat(heist);
        heist.Zone.AttackOwner();
        Assert.AreEqual(HeistFailure.None, heist.Shop.Buy(HeistPurchase.Worker));
        Run(heist, TurfWar.FightSeconds - 0.5d);

        Assert.IsTrue(heist.Zone.War.IsFighting);
        Assert.IsFalse(heist.Lift.CanLift(loot));
        Assert.IsFalse(loot.IsBeingLifted);

        Run(heist, 3d);

        Assert.IsFalse(loot.IsBeingLifted);
        Assert.IsTrue(heist.Lift.CanLift(loot));
        Assert.AreEqual(HeistFailure.None, heist.Lift.Steal(loot));
        Assert.AreEqual(loot, heist.Lift.BeatLoot);
        Assert.AreEqual(loot.LiftSeconds, loot.LiftRemainingSeconds, 0.0001d);
    }

    [Test]
    public void 내려놓은_장물은_저장하고_열어도_조각이_그대로다()
    {
        HeistManager heist = CreateGame(LootKind.Donut);
        Loot loot = StartBeat(heist);
        heist.Zone.AttackOwner();
        Run(heist, 1d);
        HeistManager restored = HeistManager.Restore(_prices, new Random(1), heist.CreateSnapshot());
        Loot kept = restored.Loot.Loots.Single(other => other.Kind == LootKind.Donut);

        Assert.AreEqual(loot.RemainingPieces, kept.RemainingPieces);
        Assert.IsTrue(kept.IsTreasure);
        Assert.IsFalse(kept.IsMarked);
    }

    // 두 번 눌러도 싸움은 한 번이고, 싸우는 동안 조각과 돈이 바뀌지 않는다.
    private static void AssertIsPutDown(HeistManager heist, Loot loot, int pieces, decimal money)
    {
        Assert.AreEqual(HeistFailure.Fighting, heist.Zone.AttackOwner());
        Assert.IsFalse(loot.IsBeingLifted);
        Assert.AreEqual(pieces, loot.RemainingPieces);
        Assert.AreEqual(money, heist.CreateSnapshot().GroundMoney.Amount);

        Run(heist, TurfWar.FightSeconds - 0.5d);

        Assert.IsTrue(heist.Zone.War.IsFighting);
        Assert.Contains(loot, heist.Loot.Loots.ToArray());
        Assert.AreEqual(pieces, loot.RemainingPieces);
        Assert.AreEqual(money, heist.CreateSnapshot().GroundMoney.Amount);
    }

    private static Loot StartBeat(HeistManager heist)
    {
        Loot loot = heist.Loot.Loots.Single(other => other.Kind != LootKind.Sugar);

        while (!loot.IsKept)
        {
            heist.Advance(StepSeconds);
        }

        HeistFailure failure = loot.Kind == LootKind.Moon ? heist.Lift.LiftMoon() : heist.Lift.Steal(loot);
        Assert.AreEqual(HeistFailure.None, failure);
        Run(heist, LiftYard.GetLeadSeconds(loot.Kind));
        Assert.AreEqual(loot, heist.Lift.BeatLoot);

        return loot;
    }

    private static void Run(HeistManager heist, double seconds)
    {
        for (double elapsed = 0d; elapsed < seconds; elapsed += StepSeconds)
        {
            heist.Advance(StepSeconds);
        }
    }

    // 절반보다 적게 남아 바로 들 수 있는 장물 하나가 놓인, 주인이 남은 구역의 판이다.
    private HeistManager CreateGame(LootKind kind, params LootKind[] liftedKinds)
    {
        var loot = new HeistLootSnapshot { Kind = kind, RemainingPieces = 20, IsTreasure = kind != LootKind.Moon };
        var snapshot = new HeistSnapshot
        {
            StageIndex = 3,
            Balance = new Money(1000m),
            GroundMoney = new Money(0m),
            Debt = new Money(0m),
            TheftsByLoot = new Dictionary<LootKind, int>(),
            LiftedKinds = liftedKinds,
            UnlockedLoot = LootKind.Donut,
            CountsByPurchase = new Dictionary<HeistPurchase, int> { [HeistPurchase.HoleWidth] = 4 },
            Ants = Enumerable.Range(0, AntCount).Select(_ => new HeistAntSnapshot
            {
                Kind = ColonyAntKind.Worker,
                CarryCounts = new int[(int)LootKind.Moon]
            }).ToArray(),
            Loots = new[] { loot },
            CountsByItem = new Dictionary<ShopItem, int>()
        };
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        heist.Lift.RequireBeat();

        return heist;
    }
}
