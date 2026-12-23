using System;
using System.Collections.Generic;
using NUnit.Framework;

// 카드의 1단계 효과와 시너지를 저장한 판을 되살려 확인한다.
public class CardSkillsTests
{
    private const double Step = 0.05d;

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _prices.Tuning.CardFirstPieces = 1000000; // 효과만 보려고 카드 화면을 띄우지 않는다

        // 떼는 양을 세는 시험이 판 길이를 맞출 때마다 깨지지 않게 여기서 정한다.
        _prices.Tuning.RaidPieceRatio = 0.05;
        _prices.Tuning.ShotPieceRatio = 0.03;
        _prices.Tuning.DominoPieceRatio = 0.25;
        _prices.Tuning.QuakePieceRatio = 0.15;
    }

    [Test]
    public void ChargeDoublesPaceForThreeSecondsEveryTwelve()
    {
        HeistManager heist = Open(LootKind.Sugar, 0);
        heist.Card.Loadout.Add(CardKind.Charge);

        Run(heist, 11.9);
        Assert.That(heist.Card.Loadout.WalkPace, Is.EqualTo(1d));
        Run(heist, 0.2);
        Assert.That(heist.Card.Loadout.WalkPace, Is.EqualTo(2d));
        Run(heist, 3d);
        Assert.That(heist.Card.Loadout.WalkPace, Is.EqualTo(1d));
    }

    // 도넛 60조각의 5%는 3개, 3%는 1개다.
    [TestCase(CardKind.Raid, 10d, 57)]
    [TestCase(CardKind.Slingshot, 8d, 59)]
    public void SkillTakesShareAndPaysOnlyAfterFlight(CardKind kind, double periodSeconds, int remaining)
    {
        HeistManager heist = Open(LootKind.Donut, 0);
        heist.Card.Loadout.Add(kind);

        Run(heist, periodSeconds + Step);

        Assert.That(heist.Loot.Loots[0].RemainingPieces, Is.EqualTo(remaining));
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(0m));
        Run(heist, 1d);
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo((60 - remaining) * 2m));
    }

    [Test]
    public void SnapshotCountsFlyingPieces()
    {
        HeistManager heist = Open(LootKind.Donut, 0);
        heist.Card.Loadout.Add(CardKind.Raid);

        Run(heist, 10d + Step);

        Assert.That(heist.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void TunnelTakesPiecesOfItsLootOnly()
    {
        HeistManager heist = Open(LootKind.Donut, 6);
        heist.Card.Loadout.Add(CardKind.Tunnel);

        Run(heist, 15d + Step);

        Assert.That(heist.Card.Skills.Tunnels.OpenLoots, Is.EquivalentTo(new[] { heist.Loot.Loots[0] }));
        Run(heist, 5d);
        Assert.That(heist.Card.Skills.Tunnels.OpenLoots, Is.Empty);
    }

    [Test]
    public void TunnelClosesWhenLootIsLifted()
    {
        HeistManager heist = Open(new[] { LootKind.Donut }, 80, AntEvolution.None, true);
        heist.Card.Loadout.Add(CardKind.TunnelNet);
        Run(heist, Step);
        Assert.That(heist.Card.Skills.Tunnels.OpenLoots, Is.EquivalentTo(new[] { heist.Loot.Loots[0] }));

        heist.Loot.Loots[0].TakePieces(30);
        Run(heist, Step);
        heist.Lift.Steal(heist.Loot.Loots[0]);
        Assert.That(heist.Loot.Loots[0].IsBeingLifted, Is.True);
        Run(heist, Step);

        Assert.That(heist.Card.Skills.Tunnels.OpenLoots, Is.Empty);
    }

    [Test]
    public void BroomSweepsGroundMoney()
    {
        HeistManager heist = Open(LootKind.Donut, 0);
        heist.Card.Loadout.Add(CardKind.Raid);
        heist.Card.Loadout.Add(CardKind.Broom);

        Run(heist, 20d + Step);

        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void MoneyWhirlCollectsAsSoonAsMoneyDrops()
    {
        HeistManager heist = Open(LootKind.Donut, 0);
        heist.Card.Loadout.Add(CardKind.Raid);
        heist.Card.Loadout.Add(CardKind.MoneyWhirl);

        Run(heist, 11d);

        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(6m));
        Assert.That(heist.Money.GroundMoney.Amount, Is.EqualTo(0m));
    }

    [Test]
    public void MatesChangeCrewNumbers()
    {
        CardLoadout plain = new(_prices.Tuning);
        CardLoadout mates = new(_prices.Tuning);

        foreach (CardKind kind in new[] { CardKind.Overtime, CardKind.Jaws, CardKind.Might, CardKind.Shovel })
        {
            mates.Add(kind);
        }

        ColonyAnt ant = new(ColonyAntKind.Worker, 0d);
        CrewStats before = CreateStats(plain);
        CrewStats after = CreateStats(mates);
        StageSpec stage = _prices.Stages[0];
        LootSpec loot = _prices.Loots[0];

        Assert.That(after.CalculateWalkSeconds(ant, stage),
            Is.EqualTo(before.CalculateWalkSeconds(ant, stage) / 1.1).Within(0.0001));
        Assert.That(after.CalculateBiteSeconds(ant, loot),
            Is.EqualTo(before.CalculateBiteSeconds(ant, loot) * 0.9).Within(0.0001));
        Assert.That(after.CalculateLiftStrength(ant),
            Is.EqualTo(before.CalculateLiftStrength(ant) * 1.2).Within(0.0001));
        Assert.That(after.CalculateHoleRate(false), Is.EqualTo(before.CalculateHoleRate(false) + 1d).Within(0.0001));
    }

    [Test]
    public void GoldPieceFollowsLoadout()
    {
        _prices.Tuning.CardGoldChance = 1d;
        CardLoadout cards = new(_prices.Tuning);
        cards.Add(CardKind.GoldPiece);

        Assert.That(CreateStats(cards).CalculatePieceAmount(10, new Loot(new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }, 0), _prices.Loots[1]), Is.EqualTo(60m));
    }

    // 바닥에서 줄어드는 돈은 그대로고 들어오는 돈만 는다. 외상도 늘어난 돈으로 갚는다.
    [Test]
    public void BundleRaisesMoneyWhoeverPicksUp()
    {
        HeistPurse purse = new();
        purse.Borrow(new Money(15m));
        purse.DropToGround(new Money(200m));
        CardLoadout cards = new(_prices.Tuning);
        cards.Add(CardKind.Bundle);

        Assert.That(purse.PickUp(100m, cards.PickupMoneyRatio), Is.EqualTo(100m));
        Assert.That(purse.GroundMoney.Amount, Is.EqualTo(100m));
        Assert.That(purse.Debt.Amount, Is.Zero);
        Assert.That(purse.Balance.Amount, Is.EqualTo(100m));
    }

    [Test]
    public void SynergyNeedsFiveAntsAndSkill()
    {
        HeistManager four = Open(LootKind.Donut, 4, AntEvolution.Sticky);
        HeistManager five = Open(LootKind.Donut, 5, AntEvolution.Sticky);
        four.Card.Loadout.Add(CardKind.Slingshot);
        five.Card.Loadout.Add(CardKind.GoldCannon);

        Run(four, Step);
        Run(five, Step);

        Assert.That(four.Card.Loadout.Has(SynergyKind.StickyCrumbs), Is.False);
        Assert.That(five.Card.Loadout.Has(SynergyKind.StickyCrumbs), Is.True);
    }

    [Test]
    public void SugarRushExtendsChargeUpToSixSeconds()
    {
        HeistManager heist = Open(LootKind.Donut, 20, AntEvolution.Sugar);
        heist.Card.Loadout.Add(CardKind.Charge);

        Run(heist, 12d + Step);
        Run(heist, 3.2);
        Assert.That(heist.Card.Loadout.WalkPace, Is.EqualTo(2d));
        Run(heist, 3d);
        Assert.That(heist.Card.Loadout.WalkPace, Is.EqualTo(1d));
    }

    [Test]
    public void EndlessMarchWithSugarRushRunsFaster()
    {
        HeistManager heist = Open(LootKind.Donut, 5, AntEvolution.Sugar);
        heist.Card.Loadout.Add(CardKind.EndlessMarch);

        Run(heist, 1d);

        Assert.That(heist.Card.Loadout.WalkPace, Is.EqualTo(2.5));
    }

    [Test]
    public void CrackDoublesBitePaceForFiveSeconds()
    {
        HeistManager heist = Open(LootKind.Donut, 5, AntEvolution.IronJaw);
        heist.Card.Loadout.Add(CardKind.Raid);

        Run(heist, 10d + Step);
        Run(heist, Step);
        Assert.That(heist.Card.Loadout.BitePace, Is.EqualTo(2d));
        Run(heist, 5d);
        Assert.That(heist.Card.Loadout.BitePace, Is.EqualTo(1d));
    }

    // 각설탕을 일개미가 들면 가장 가까운 도넛의 25%가 부서진다.
    [Test]
    public void DominoBreaksNearestLootAndSparesMoon()
    {
        _prices.Loots[(int)LootKind.Donut].BiteSeconds = 100;
        LootKind[] kinds = { LootKind.Sugar, LootKind.Moon, LootKind.Donut };
        HeistManager heist = Open(kinds, 6, AntEvolution.None, true);
        heist.Card.Loadout.Add(CardKind.Domino);

        heist.Loot.Loots[0].TakePieces(6);
        Run(heist, Step);
        heist.Lift.Steal(heist.Loot.Loots[0]);
        Run(heist, 8d, loot => loot.Kind == LootKind.Donut && loot.RemainingPieces < 60);

        Assert.That(heist.Loot.Loots[heist.Loot.Loots.Count - 1].RemainingPieces, Is.LessThanOrEqualTo(45));
    }

    [Test]
    public void ChainedQuakeEnds()
    {
        LootKind[] kinds = { LootKind.Sugar, LootKind.Sugar, LootKind.Sugar, LootKind.Sugar };
        HeistManager heist = Open(kinds, 40, AntEvolution.Merchant, true);
        heist.Card.Loadout.Add(CardKind.ChainHeist);

        heist.Loot.Loots[0].TakePieces(6);
        Run(heist, Step);
        heist.Lift.Steal(heist.Loot.Loots[0]);
        Run(heist, 30d);

        Assert.That(heist.Card.Loadout.Has(SynergyKind.Earthquake), Is.True);
        Assert.That(heist.Loot.Loots, Is.Empty);
    }

    private CrewStats CreateStats(CardLoadout cards)
    {
        Random random = new(1);

        return new CrewStats(_prices, new CrewLevels(_prices.Purchases),
            HeistTestPrices.CreateMarket(_prices, random), random, cards);
    }

    private HeistManager Open(LootKind kind, int antCount, AntEvolution evolution = AntEvolution.None)
    {
        return Open(new[] { kind }, antCount, evolution);
    }

    // hasTreasure이면 첫 장물이 진짜 장물이다.
    private HeistManager Open(LootKind[] kinds, int antCount, AntEvolution evolution, bool hasTreasure = false)
    {
        List<HeistAntSnapshot> ants = new();
        List<HeistLootSnapshot> loots = new();

        for (int i = 0; i < antCount; i++)
        {
            ants.Add(new HeistAntSnapshot
            {
                Kind = ColonyAntKind.Worker, Evolution = evolution, CarryCounts = new int[(int)LootKind.Moon]
            });
        }

        foreach (LootKind kind in kinds)
        {
            loots.Add(new HeistLootSnapshot
            {
                Kind = kind, RemainingPieces = _prices.Loots[(int)kind].Pieces,
                IsTreasure = hasTreasure && loots.Count == 0
            });
        }

        HeistSnapshot snapshot = new()
        {
            StageIndex = 4,
            Balance = new Money(0m),
            GroundMoney = new Money(0m),
            UnlockedLoot = LootKind.Car,
            LiftedKinds = new List<LootKind>(),
            CountsByPurchase = new Dictionary<HeistPurchase, int>(),
            Ants = ants,
            Loots = loots,
            CountsByItem = new Dictionary<ShopItem, int>(),
            TheftsByLoot = new Dictionary<LootKind, int>()
        };

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }

    private static void Run(HeistManager heist, double seconds, Func<Loot, bool> isDone = null)
    {
        for (int i = 0; i < (int)Math.Round(seconds / Step); i++)
        {
            heist.Advance(Step);

            foreach (Loot loot in heist.Loot.Loots)
            {
                if (isDone != null && isDone(loot))
                {
                    return;
                }
            }
        }
    }
}
