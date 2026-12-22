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
    }

    [Test]
    public void ChargeDoublesPaceForThreeSecondsEveryTwelve()
    {
        HeistGame game = Open(LootKind.Sugar, 0);
        game.Cards.Add(CardKind.Charge);

        Run(game, 11.9);
        Assert.That(game.Cards.WalkPace, Is.EqualTo(1d));
        Run(game, 0.2);
        Assert.That(game.Cards.WalkPace, Is.EqualTo(2d));
        Run(game, 3d);
        Assert.That(game.Cards.WalkPace, Is.EqualTo(1d));
    }

    // 도넛 60조각의 5%는 3개, 3%는 1개다.
    [TestCase(CardKind.Raid, 10d, 57)]
    [TestCase(CardKind.Slingshot, 8d, 59)]
    public void SkillTakesShareAndPaysOnlyAfterFlight(CardKind kind, double periodSeconds, int remaining)
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Add(kind);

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
        game.Cards.Add(CardKind.Raid);

        Run(game, 10d + Step);

        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void TunnelTakesPiecesOfItsLootOnly()
    {
        HeistGame game = Open(LootKind.Donut, 6);
        game.Cards.Add(CardKind.Tunnel);

        Run(game, 15d + Step);

        Assert.That(game.Skills.Tunnels.OpenLoots, Is.EquivalentTo(new[] { game.Loots[0] }));
        Run(game, 5d);
        Assert.That(game.Skills.Tunnels.OpenLoots, Is.Empty);
    }

    [Test]
    public void BroomSweepsGroundMoney()
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Add(CardKind.Raid);
        game.Cards.Add(CardKind.Broom);

        Run(game, 20d + Step);

        Assert.That(game.Balance.Amount, Is.EqualTo(6m));
    }

    [Test]
    public void MoneyWhirlCollectsAsSoonAsMoneyDrops()
    {
        HeistGame game = Open(LootKind.Donut, 0);
        game.Cards.Add(CardKind.Raid);
        game.Cards.Add(CardKind.MoneyWhirl);

        Run(game, 11d);

        Assert.That(game.Balance.Amount, Is.EqualTo(6m));
        Assert.That(game.GroundMoney.Amount, Is.EqualTo(0m));
    }

    [Test]
    public void MatesChangeCrewNumbers()
    {
        CardLoadout plain = new(new CardTuning());
        CardLoadout mates = new(new CardTuning());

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
    public void GoldPieceAndBigPalmFollowLoadout()
    {
        CardLoadout cards = new(new CardTuning { GoldChance = 1d });
        cards.Add(CardKind.GoldPiece);
        cards.Add(CardKind.BigPalm);

        Assert.That(CreateStats(cards).CalculatePieceAmount(10, _prices.Loots[1]), Is.EqualTo(60m));
        Assert.That(cards.PickupRadiusRatio, Is.EqualTo(1.5));
    }

    [Test]
    public void SynergyNeedsFiveAntsAndSkill()
    {
        HeistGame four = Open(LootKind.Donut, 4, AntEvolution.Sticky);
        HeistGame five = Open(LootKind.Donut, 5, AntEvolution.Sticky);
        four.Cards.Add(CardKind.Slingshot);
        five.Cards.Add(CardKind.GoldCannon);

        Run(four, Step);
        Run(five, Step);

        Assert.That(four.Cards.Has(SynergyKind.StickyCrumbs), Is.False);
        Assert.That(five.Cards.Has(SynergyKind.StickyCrumbs), Is.True);
    }

    [Test]
    public void SugarRushExtendsChargeUpToSixSeconds()
    {
        HeistGame game = Open(LootKind.Donut, 20, AntEvolution.Sugar);
        game.Cards.Add(CardKind.Charge);

        Run(game, 12d + Step);
        Run(game, 3.2);
        Assert.That(game.Cards.WalkPace, Is.EqualTo(2d));
        Run(game, 3d);
        Assert.That(game.Cards.WalkPace, Is.EqualTo(1d));
    }

    [Test]
    public void EndlessMarchWithSugarRushRunsFaster()
    {
        HeistGame game = Open(LootKind.Donut, 5, AntEvolution.Sugar);
        game.Cards.Add(CardKind.EndlessMarch);

        Run(game, 1d);

        Assert.That(game.Cards.WalkPace, Is.EqualTo(2.5));
    }

    [Test]
    public void CrackDoublesBitePaceForFiveSeconds()
    {
        HeistGame game = Open(LootKind.Donut, 5, AntEvolution.IronJaw);
        game.Cards.Add(CardKind.Raid);

        Run(game, 10d + Step);
        Run(game, Step);
        Assert.That(game.Cards.BitePace, Is.EqualTo(2d));
        Run(game, 5d);
        Assert.That(game.Cards.BitePace, Is.EqualTo(1d));
    }

    // 각설탕 12조각을 일개미가 들면 가장 가까운 도넛의 25%가 부서진다.
    [Test]
    public void DominoBreaksNearestLootAndSparesMoon()
    {
        HeistGame game = Open(new[] { LootKind.Sugar, LootKind.Moon, LootKind.Donut }, 6, AntEvolution.None);
        game.Cards.Add(CardKind.Domino);

        game.ToggleMark(game.Loots[0]);
        Run(game, 8d, loot => loot.Kind == LootKind.Donut && loot.RemainingPieces < 60);

        Assert.That(game.Loots[game.Loots.Count - 1].RemainingPieces, Is.LessThanOrEqualTo(45));
    }

    [Test]
    public void ChainedQuakeEnds()
    {
        LootKind[] kinds = { LootKind.Sugar, LootKind.Sugar, LootKind.Sugar, LootKind.Sugar };
        HeistGame game = Open(kinds, 40, AntEvolution.Merchant);
        game.Cards.Add(CardKind.ChainHeist);

        game.ToggleMark(game.Loots[0]);
        Run(game, 30d);

        Assert.That(game.Cards.Has(SynergyKind.Earthquake), Is.True);
        Assert.That(game.Loots, Is.Empty);
    }

    private CrewStats CreateStats(CardLoadout cards)
    {
        Random random = new(1);

        return new CrewStats(_prices.Tuning, new CrewLevels(_prices.Purchases),
            new BlackMarket(_prices.ShopItems, random), random, cards);
    }

    private HeistGame Open(LootKind kind, int antCount, AntEvolution evolution = AntEvolution.None)
    {
        return Open(new[] { kind }, antCount, evolution);
    }

    private HeistGame Open(LootKind[] kinds, int antCount, AntEvolution evolution)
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
            loots.Add(new HeistLootSnapshot { Kind = kind, RemainingPieces = _prices.Loots[(int)kind].Pieces });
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
            EquipmentByKind = new Dictionary<ColonyAntKind, ShopItem>()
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
