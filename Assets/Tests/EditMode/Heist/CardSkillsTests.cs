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
        HeistGame game = Open(LootKind.Sugar, 0);
        game.Cards.Loadout.Add(CardKind.Charge);

        Run(game, 11.9);
        Assert.That(game.Cards.Loadout.WalkPace, Is.EqualTo(1d));
        Run(game, 0.2);
        Assert.That(game.Cards.Loadout.WalkPace, Is.EqualTo(2d));
        Run(game, 3d);
        Assert.That(game.Cards.Loadout.WalkPace, Is.EqualTo(1d));
    }

    // 도넛 60조각의 5%는 3개, 3%는 1개다.
    [TestCase(CardKind.Raid, 10d, 57)]
    [TestCase(CardKind.Slingshot, 8d, 59)]
    public void SkillTakesShareAndPaysOnlyAfterFlight(CardKind kind, double periodSeconds, int remaining)
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Loadout.Add(kind);

        Run(game, periodSeconds + Step);

        Assert.That(game.Loots[0].RemainingPieces, Is.EqualTo(remaining));
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(0m));
        Run(game, 1d);
        Assert.That(game.GroundMoney.Amount, Is.EqualTo((60 - remaining) * 2m));
    }

    [Test]
    public void SnapshotCountsFlyingPieces()
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Loadout.Add(CardKind.Raid);

        Run(game, 10d + Step);

        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void TunnelTakesPiecesOfItsLootOnly()
    {
        HeistGame game = Open(LootKind.Donut, 6);
        game.Cards.Loadout.Add(CardKind.Tunnel);

        Run(game, 15d + Step);

        Assert.That(game.Cards.Skills.Tunnels.OpenLoots, Is.EquivalentTo(new[] { game.Loots[0] }));
        Run(game, 5d);
        Assert.That(game.Cards.Skills.Tunnels.OpenLoots, Is.Empty);
    }

    [Test]
    public void TunnelClosesWhenLootIsLifted()
    {
        HeistGame game = Open(new[] { LootKind.Donut }, 80, AntEvolution.None, true);
        game.Cards.Loadout.Add(CardKind.TunnelNet);
        Run(game, Step);
        Assert.That(game.Cards.Skills.Tunnels.OpenLoots, Is.EquivalentTo(new[] { game.Loots[0] }));

        game.Loots[0].TakePieces(30);
        Run(game, Step);
        game.Steal(game.Loots[0]);
        Assert.That(game.Loots[0].IsBeingLifted, Is.True);
        Run(game, Step);

        Assert.That(game.Cards.Skills.Tunnels.OpenLoots, Is.Empty);
    }

    [Test]
    public void BroomSweepsGroundMoney()
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Loadout.Add(CardKind.Raid);
        game.Cards.Loadout.Add(CardKind.Broom);

        Run(game, 20d + Step);

        Assert.That(game.Balance.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void MoneyWhirlCollectsAsSoonAsMoneyDrops()
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Loadout.Add(CardKind.Raid);
        game.Cards.Loadout.Add(CardKind.MoneyWhirl);

        Run(game, 11d);

        Assert.That(game.Balance.Amount, Is.EqualTo(6m));
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(0m));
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
        HeistGame four = Open(LootKind.Donut, 4, AntEvolution.Sticky);
        HeistGame five = Open(LootKind.Donut, 5, AntEvolution.Sticky);
        four.Cards.Loadout.Add(CardKind.Slingshot);
        five.Cards.Loadout.Add(CardKind.GoldCannon);

        Run(four, Step);
        Run(five, Step);

        Assert.That(four.Cards.Loadout.Has(SynergyKind.StickyCrumbs), Is.False);
        Assert.That(five.Cards.Loadout.Has(SynergyKind.StickyCrumbs), Is.True);
    }

    [Test]
    public void SugarRushExtendsChargeUpToSixSeconds()
    {
        HeistGame game = Open(LootKind.Donut, 20, AntEvolution.Sugar);
        game.Cards.Loadout.Add(CardKind.Charge);

        Run(game, 12d + Step);
        Run(game, 3.2);
        Assert.That(game.Cards.Loadout.WalkPace, Is.EqualTo(2d));
        Run(game, 3d);
        Assert.That(game.Cards.Loadout.WalkPace, Is.EqualTo(1d));
    }

    [Test]
    public void EndlessMarchWithSugarRushRunsFaster()
    {
        HeistGame game = Open(LootKind.Donut, 5, AntEvolution.Sugar);
        game.Cards.Loadout.Add(CardKind.EndlessMarch);

        Run(game, 1d);

        Assert.That(game.Cards.Loadout.WalkPace, Is.EqualTo(2.5));
    }

    [Test]
    public void CrackDoublesBitePaceForFiveSeconds()
    {
        HeistGame game = Open(LootKind.Donut, 5, AntEvolution.IronJaw);
        game.Cards.Loadout.Add(CardKind.Raid);

        Run(game, 10d + Step);
        Run(game, Step);
        Assert.That(game.Cards.Loadout.BitePace, Is.EqualTo(2d));
        Run(game, 5d);
        Assert.That(game.Cards.Loadout.BitePace, Is.EqualTo(1d));
    }

    // 각설탕을 일개미가 들면 가장 가까운 도넛의 25%가 부서진다.
    [Test]
    public void DominoBreaksNearestLootAndSparesMoon()
    {
        _prices.Loots[(int)LootKind.Donut].BiteSeconds = 100;
        LootKind[] kinds = { LootKind.Sugar, LootKind.Moon, LootKind.Donut };
        HeistGame game = Open(kinds, 6, AntEvolution.None, true);
        game.Cards.Loadout.Add(CardKind.Domino);

        game.Loots[0].TakePieces(6);
        Run(game, Step);
        game.Steal(game.Loots[0]);
        Run(game, 8d, loot => loot.Kind == LootKind.Donut && loot.RemainingPieces < 60);

        Assert.That(game.Loots[game.Loots.Count - 1].RemainingPieces, Is.LessThanOrEqualTo(45));
    }

    [Test]
    public void ChainedQuakeEnds()
    {
        LootKind[] kinds = { LootKind.Sugar, LootKind.Sugar, LootKind.Sugar, LootKind.Sugar };
        HeistGame game = Open(kinds, 40, AntEvolution.Merchant, true);
        game.Cards.Loadout.Add(CardKind.ChainHeist);

        game.Loots[0].TakePieces(6);
        Run(game, Step);
        game.Steal(game.Loots[0]);
        Run(game, 30d);

        Assert.That(game.Cards.Loadout.Has(SynergyKind.Earthquake), Is.True);
        Assert.That(game.Loots, Is.Empty);
    }

    private CrewStats CreateStats(CardLoadout cards)
    {
        Random random = new(1);

        return new CrewStats(_prices, new CrewLevels(_prices.Purchases),
            new BlackMarket(_prices.ShopItems, random), random, cards);
    }

    private HeistGame Open(LootKind kind, int antCount, AntEvolution evolution = AntEvolution.None)
    {
        return Open(new[] { kind }, antCount, evolution);
    }

    // hasTreasure이면 첫 장물이 진짜 장물이다.
    private HeistGame Open(LootKind[] kinds, int antCount, AntEvolution evolution, bool hasTreasure = false)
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
            EquipmentByKind = new Dictionary<ColonyAntKind, ShopItem>(),
            TheftsByLoot = new Dictionary<LootKind, int>()
        };

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }

    private static void Run(HeistGame game, double seconds, Func<Loot, bool> isDone = null)
    {
        for (int i = 0; i < (int)Math.Round(seconds / Step); i++)
        {
            game.Advance(Step);

            foreach (Loot loot in game.Loots)
            {
                if (isDone != null && isDone(loot))
                {
                    return;
                }
            }
        }
    }
}
