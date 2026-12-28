using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 총공격의 힘 견주기, 이기고 지는 때, 회복, 개미와 돈이 그대로인지를 확인한다.
public class TurfWarTests
{
    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 카드 화면이 판을 멈추지 않게 한다
        _prices.Stages[1].OwnerStrength = 10; // 힘을 견주는 규칙만 보므로 값을 맞춰도 바뀌지 않게 한다
    }

    private static HeistAntSnapshot CreateAnt(ColonyAntKind kind, bool isCapo = false)
    {
        return new HeistAntSnapshot { Kind = kind, IsCapo = isCapo, CarryCounts = new[] { 1, 2, 0, 0 } };
    }

    private HeistManager CreateGame(int workerCount, int seed = 1, params HeistAntSnapshot[] others)
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.Ants = Enumerable.Repeat(CreateAnt(ColonyAntKind.Worker), workerCount).Concat(others).ToArray();

        return HeistManager.Restore(_prices, new Random(seed), snapshot);
    }

    private static void Run(HeistManager heist, double seconds)
    {
        for (int i = 0; i < Math.Round(seconds * 10); i++)
        {
            heist.Advance(0.1);
        }
    }

    // 간부와 조원 넷은 합쳐서 여섯이다.
    [Test]
    public void StrengthAddsUpByAntKind()
    {
        HeistManager heist = CreateGame(6, 1, CreateAnt(ColonyAntKind.Winged), CreateAnt(ColonyAntKind.Soldier),
            CreateAnt(ColonyAntKind.Worker, true));

        Assert.That(heist.Zone.War.CrewStrength, Is.EqualTo(2 + 3 + 4 + 6));
        Assert.That(heist.Zone.War.OwnerStrength, Is.EqualTo(10));
    }

    [TestCase(7, FightOdds.Losing)]
    [TestCase(8, FightOdds.Close)]
    [TestCase(9, FightOdds.Close)]
    [TestCase(10, FightOdds.Winning)]
    [TestCase(11, FightOdds.Winning)]
    public void OddsFollowStrength(int workerCount, FightOdds odds)
    {
        Assert.That(CreateGame(workerCount).Zone.War.Odds, Is.EqualTo(odds));
    }

    [Test]
    public void EnoughStrengthAlwaysWinsAndShortStrengthAlwaysLoses([Range(1, 12)] int seed)
    {
        HeistManager strong = CreateGame(11, seed);
        HeistManager weak = CreateGame(7, seed);
        strong.Zone.AttackOwner();
        weak.Zone.AttackOwner();
        Run(strong, 8.1);
        Run(weak, 8.1);

        Assert.That(strong.Zone.StageIndex, Is.EqualTo(1));
        Assert.That(strong.Zone.War.IsRecovering, Is.False);
        Assert.That(weak.Zone.StageIndex, Is.Zero);
        Assert.That(weak.Zone.War.IsRecovering, Is.True);
    }

    // 주인의 70%에서 0, 85%에서 절반, 100%에서 1이다.
    [TestCase(14, 0d)]
    [TestCase(17, 0.5d)]
    [TestCase(20, 1d)]
    public void WinChanceRisesEvenlyBetweenLimits(int workerCount, double chance)
    {
        _prices.Stages[1].OwnerStrength = 20;

        Assert.That(CreateGame(workerCount).Zone.War.WinChance, Is.EqualTo(chance).Within(0.0001));
    }

    [Test]
    public void WinsAsOftenAsShownChance()
    {
        int eight = Enumerable.Range(1, 300).Count(seed => WinsWith(8, seed));
        int nine = Enumerable.Range(1, 300).Count(seed => WinsWith(9, seed));

        // 8은 셋 중 하나, 9는 셋 중 둘이다.
        Assert.That(eight, Is.InRange(75, 125));
        Assert.That(nine, Is.InRange(175, 225));
    }

    [Test]
    public void LoyaltyAddsTenthOfStrength()
    {
        HeistManager heist = CreateGame(20);
        heist.Card.Loadout.Add(CardKind.Loyalty);

        Assert.That(heist.Zone.War.CrewStrength, Is.EqualTo(22));
    }

    // 싸우기 전에 가졌으면 15초, 멍든 뒤에 얻어도 남은 시간이 15초로 준다.
    [Test]
    public void FirstAidHalvesRecovery([Values] bool isPickedAfterLosing)
    {
        HeistManager heist = CreateGame(5);
        heist.Zone.AttackOwner();
        Run(heist, isPickedAfterLosing ? 8.1 : 4);
        heist.Card.Loadout.Add(CardKind.FirstAid);
        Run(heist, isPickedAfterLosing ? 0.1 : 4.1);

        Assert.That(heist.Zone.War.RecoveryRemainingSeconds, Is.InRange(14.7, 15));
        Run(heist, 15.2);
        Assert.That(heist.Ant.Ants.Any(ant => ant.IsBruised), Is.False);
    }

    [Test]
    public void BackDealCutsTollByFifth()
    {
        HeistSnapshot snapshot = CreateGame(5).CreateSnapshot();
        decimal toll = _prices.Stages[1].ExpandCost * 0.8m;
        snapshot.Balance = new Money(toll);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        Assert.That(heist.Zone.ExpandStage(), Is.EqualTo(HeistFailure.NotEnoughMoney));

        heist.Card.Loadout.Add(CardKind.BackDeal);

        Assert.That(heist.Zone.Toll.Amount, Is.EqualTo(toll));
        Assert.That(heist.Zone.ExpandStage(), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Money.Balance.Amount, Is.Zero);
    }

    [Test]
    public void EveryAntComesBackUnchanged([Values(6, 14)] int workerCount)
    {
        HeistManager heist = CreateGame(workerCount, 1, CreateAnt(ColonyAntKind.Worker, true));
        List<ColonyAnt> before = heist.Ant.Ants.ToList();
        int[] carryCounts = before.Select(ant => ant.CarryCount).ToArray();
        heist.Zone.AttackOwner();

        Assert.That(heist.Ant.Ants.All(ant => ant.State == AntState.Fighting), Is.True);
        Assert.That(heist.Ant.Ants.Select(ant => ant.CarryCount), Is.EqualTo(carryCounts));

        Run(heist, 8.1);

        Assert.That(heist.Ant.Ants, Is.EqualTo(before));
        Assert.That(heist.Ant.Ants.Any(ant => ant.State == AntState.Fighting), Is.False);
        Assert.That(heist.Shop.Capos.Count, Is.EqualTo(1));
    }

    // 어느 순간에 싸우러 가도 물고 있던 짐의 값이 사라지거나 두 번 생기지 않는다.
    [Test]
    public void AttackingKeepsCarriedMoneyAndQueue([Range(1, 12)] int second)
    {
        HeistManager heist = CreateGame(20);
        Run(heist, second);
        decimal before = heist.CreateSnapshot().GroundMoney.Amount;

        Assert.That(heist.Zone.AttackOwner(), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(before));
        Assert.That(heist.Ant.HoleQueue, Is.Empty);
        Assert.That(heist.Loot.Loots.Sum(loot => loot.BiterCount), Is.Zero);
    }

    [Test]
    public void FightingAntsDoNotWork()
    {
        HeistManager heist = CreateGame(10);
        Run(heist, 3);
        heist.Zone.AttackOwner();
        int pieces = heist.Loot.Loots.Sum(loot => loot.RemainingPieces);
        Run(heist, 7.5);

        Assert.That(heist.Zone.War.IsFighting, Is.True);
        Assert.That(heist.Loot.Loots.Sum(loot => loot.RemainingPieces), Is.EqualTo(pieces));
    }

    [Test]
    public void TributeIsRefusedOnlyWhileFighting()
    {
        HeistSnapshot snapshot = CreateGame(5).CreateSnapshot();
        snapshot.Balance = new Money(1000m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        heist.Zone.AttackOwner();

        Assert.That(heist.Zone.ExpandStage(), Is.EqualTo(HeistFailure.Fighting));
        Assert.That(heist.Zone.AttackOwner(), Is.EqualTo(HeistFailure.Fighting));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(1000m));

        Run(heist, 8.1);

        Assert.That(heist.Zone.AttackOwner(), Is.EqualTo(HeistFailure.Recovering));
        Assert.That(heist.Zone.ExpandStage(), Is.EqualTo(HeistFailure.None));
        Assert.That(heist.Zone.StageIndex, Is.EqualTo(1));
    }

    [Test]
    public void BruisesHalvePaceForThirtySeconds()
    {
        HeistManager heist = CreateGame(5);
        heist.Zone.AttackOwner();
        Run(heist, 8.1);

        Assert.That(heist.Ant.Ants.All(ant => ant.IsBruised), Is.True);
        Assert.That(heist.Ant.Ants[0].WorkPace, Is.EqualTo(0.5));

        Run(heist, 29.5);
        Assert.That(heist.Zone.CheckAttack(), Is.EqualTo(HeistFailure.Recovering));

        Run(heist, 1);
        Assert.That(heist.Ant.Ants.Any(ant => ant.IsBruised), Is.False);
        Assert.That(heist.Zone.CheckAttack(), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void SavingWhileFightingGoesBackToBeforeFight()
    {
        HeistManager heist = CreateGame(10);
        heist.Zone.AttackOwner();
        Run(heist, 4);
        HeistManager restored = HeistManager.Restore(_prices, new Random(1), heist.CreateSnapshot());

        Assert.That(restored.Zone.StageIndex, Is.Zero);
        Assert.That(restored.Zone.War.IsFighting, Is.False);
        Assert.That(restored.Ant.Ants.Count, Is.EqualTo(10));
        Assert.That(restored.Zone.CheckAttack(), Is.EqualTo(HeistFailure.None));
    }

    [Test]
    public void LastStageHasNoOwner()
    {
        HeistSnapshot snapshot = CreateGame(28).CreateSnapshot();
        snapshot.StageIndex = 4;
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        Assert.That(heist.Zone.AttackOwner(), Is.EqualTo(HeistFailure.MaxReached));
        Assert.That(heist.Zone.ExpandStage(), Is.EqualTo(HeistFailure.MaxReached));
    }

    private bool WinsWith(int workerCount, int seed)
    {
        HeistManager heist = CreateGame(workerCount, seed);
        heist.Zone.AttackOwner();
        Run(heist, 8.1);

        return heist.Zone.StageIndex == 1;
    }
}
