using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 막대, 뽑기, 고르기, 액티브 카드, 카드 저장을 확인한다.
public class CardDeckTests
{
    private HeistPriceTable _prices;
    private HeistManager _heist;

    private CardDeck Deck => _heist.Card.Deck;

    [SetUp]
    public void SetUp()
    {
        _prices = HeistTestPrices.Create();
        _heist = new HeistManager(_prices, new Random(1));
    }

    [Test]
    public void BarThresholdGrowsAndOverflowOpensNextOffer()
    {
        Deck.CountPieces(Deck.NeededPieces - 1);
        Deck.Refresh();
        Assert.That(Deck.IsChoosing, Is.False);

        Deck.CountPieces(1 + 90 + 5); // 첫 막대 44, 둘째 막대 90이다
        Deck.Refresh();
        Assert.That(Deck.IsChoosing, Is.True);
        Assert.That(Deck.Pick(Deck.Offer[0]), Is.True);

        Assert.That((Deck.IsChoosing, Deck.PickCount, Deck.BarPieces), Is.EqualTo((true, 1, 5)));
    }

    [Test]
    public void HeldDeckKeepsFillingAndOffersAfterRelease()
    {
        Deck.Hold();
        Deck.CountPieces(Deck.NeededPieces);
        _heist.Advance(0.1);
        Assert.That(Deck.IsChoosing, Is.False);
        Assert.That(Deck.BarPieces, Is.EqualTo(Deck.NeededPieces));

        Deck.Release();
        _heist.Advance(0.1);
        Assert.That(Deck.IsChoosing, Is.True);
    }

    [Test]
    public void OfferNeverRepeatsOwnedCardsAndMixesOneActiveAtMost()
    {
        HashSet<CardKind> owned = new();

        for (int i = 0; i < 40; i++)
        {
            bool hasAutoCard = OpenOffer();

            Assert.That(Deck.Offer, Is.Unique);
            Assert.That(Deck.Offer.Where(kind => !IsActive(kind)), Has.None.Matches<CardKind>(owned.Contains));
            Assert.That(Deck.Offer.Count(IsActive), hasAutoCard ? Is.LessThanOrEqualTo(1) : Is.EqualTo(3));

            CardKind picked = Deck.Offer.OrderBy(kind => kind).First();
            Deck.Pick(picked);

            if (!IsActive(picked))
            {
                owned.Add(picked);
            }
        }

        Assert.That(Deck.UsedSlotCount, Is.EqualTo(6));
        Assert.That(Deck.Offer, Is.All.Matches<CardKind>(IsActive));
    }

    [Test]
    public void SkillAndMateGuaranteeEvolution()
    {
        _heist.Card.Loadout.Add(CardKind.Raid);
        _heist.Card.Loadout.Add(CardKind.Jaws);

        OpenOffer();

        Assert.That(Deck.Offer, Does.Contain(CardKind.AntRain));
        Deck.Pick(CardKind.AntRain);
        Assert.That(Deck.UsedSlotCount, Is.EqualTo(2));
    }

    [Test]
    public void OwnedMateIsFoundFromEitherSideOnly()
    {
        CardLoadout loadout = new(HeistTestPrices.Create().Tuning);
        CardDeck deck = new(loadout, null, new Random(1));
        loadout.Add(CardKind.Charge);
        loadout.Add(CardKind.Jaws);

        Assert.That(deck.FindOwnedMate(CardKind.Overtime), Is.EqualTo(CardKind.Charge));
        Assert.That(deck.FindOwnedMate(CardKind.Raid), Is.EqualTo(CardKind.Jaws));
        Assert.That(deck.FindOwnedMate(CardKind.Command), Is.Null);
        Assert.That(deck.FindOwnedMate(CardKind.EndlessMarch), Is.Null);
        Assert.That(deck.FindOwnedMate(CardKind.Whistle), Is.Null);
        Assert.That(deck.FindOwnedMate(CardKind.BackDeal), Is.Null);
    }

    [Test]
    public void PickCountsOnceAndRerollOncePerOffer()
    {
        OpenOffer();
        CardKind picked = Deck.Offer[0];

        Assert.That(Deck.Reroll(), Is.True);
        Assert.That(Deck.Reroll(), Is.False);
        picked = Deck.Offer[0];
        Assert.That(Deck.Pick(picked), Is.True);
        Assert.That(Deck.Pick(picked), Is.False);
    }

    [Test]
    public void GameStopsWhileChoosing()
    {
        OpenOffer();
        double remaining = _heist.Ant.Ants[0].RemainingSeconds;

        _heist.Advance(1d);

        Assert.That(_heist.Ant.Ants[0].RemainingSeconds, Is.EqualTo(remaining));
    }

    [Test]
    public void ActiveFiresOnPickAndIsNotRestored()
    {
        OpenOfferWith(CardKind.Whistle);
        Deck.Pick(CardKind.Whistle);
        _heist.Advance(0.1);
        Assert.That(_heist.Card.Loadout.WalkPace, Is.EqualTo(1.5));

        HeistManager restored = HeistManager.Restore(_prices, new Random(1), _heist.CreateSnapshot());

        Assert.That(restored.Card.Actives.GetRemainingSeconds(CardKind.Whistle), Is.Zero);
        Assert.That(restored.Card.Loadout.Cards, Is.Empty);
    }

    [Test]
    public void PremiumDoublesMoneyEnteringHole()
    {
        OpenOfferWith(CardKind.Premium);
        Deck.Pick(CardKind.Premium);
        _heist.Advance(0.1);

        for (int i = 0; i < 90; i++)
        {
            _heist.Advance(0.1);
        }

        HeistManager plain = new(_prices, new Random(1));

        for (int i = 0; i < 91; i++)
        {
            plain.Advance(0.1);
        }

        Assert.That(plain.Money.GroundMoney.Amount, Is.GreaterThan(0m));
        Assert.That(_heist.Money.GroundMoney.Amount, Is.EqualTo(plain.Money.GroundMoney.Amount * 2m));
    }

    [Test]
    public void AllOutAimsAtLargestLoot()
    {
        HeistSnapshot snapshot = _heist.CreateSnapshot();
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 12 },
            new HeistLootSnapshot { Kind = LootKind.Donut, RemainingPieces = 60 }
        };
        _heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        OpenOfferWith(CardKind.AllOut);
        Deck.Pick(CardKind.AllOut);
        _heist.Advance(0.1);

        Assert.That(_heist.Card.Loadout.RushLoot.Kind, Is.EqualTo(LootKind.Donut));
        Assert.That(_heist.Card.Loadout.BitePace, Is.EqualTo(2d));
    }

    [Test]
    public void RestoreKeepsBarCardsAndSameOffer()
    {
        _heist.Card.Loadout.Add(CardKind.Command);
        OpenOffer();
        Deck.CountPieces(7);

        CardDeck restored = HeistManager.Restore(_prices, new Random(2), _heist.CreateSnapshot()).Card.Deck;

        Assert.That(restored.Offer, Is.EqualTo(Deck.Offer));
        Assert.That(restored.BarPieces, Is.EqualTo(Deck.BarPieces));
        Assert.That(restored.UsedSlotCount, Is.EqualTo(1));
    }

    // 간부가 없으면 지휘가, 맞설 주인이 없으면 총공격에 쓰는 카드가 할 일이 없다.
    [Test]
    public void CardsWithNothingToDoAreNotOffered()
    {
        HeistSnapshot snapshot = _heist.CreateSnapshot();
        snapshot.StageIndex = 4;
        _heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        CardKind[] useless = { CardKind.Command, CardKind.Loyalty, CardKind.FirstAid, CardKind.BackDeal };
        OpenOffer();

        for (int i = 0; i < 100; i++)
        {
            Assert.That(Deck.Offer.Intersect(useless), Is.Empty);
            Deck.Restore(new CardSnapshot { Offer = Deck.Offer.ToArray() });
            Deck.Reroll();
        }
    }

    [Test]
    public void PassivesTakeSlotsAndAreNotActives()
    {
        _heist.Card.Loadout.Add(CardKind.FirstAid);
        _heist.Card.Loadout.Add(CardKind.BackDeal);

        Assert.That(Deck.UsedSlotCount, Is.EqualTo(2));
        Assert.That(CardDeck.IsActive(CardKind.FirstAid) || CardDeck.IsEvolution(CardKind.BackDeal), Is.False);
    }

    [Test]
    public void MoonArrivalOpensNoOffer()
    {
        _prices.Tuning.CardFirstPieces = 1;
        HeistSnapshot snapshot = _heist.CreateSnapshot();
        snapshot.Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Moon, RemainingPieces = 2 } };
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { [HeistPurchase.HoleWidth] = 4 };
        _heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        _heist.Advance(0.1);
        Assert.That(_heist.Lift.LiftMoon(), Is.EqualTo(HeistFailure.None));

        for (int i = 0; i < 1000 && !_heist.IsFinished; i++)
        {
            _heist.Advance(0.1);
        }

        Assert.That(_heist.IsFinished, Is.True);
        Assert.That(Deck.IsChoosing, Is.False);
    }

    [Test]
    public void OfferWaitsUntilBeatEnds()
    {
        HeistSnapshot snapshot = _heist.CreateSnapshot();
        snapshot.Loots = new[]
        {
            new HeistLootSnapshot { Kind = LootKind.Sugar, RemainingPieces = 2, IsTreasure = true }
        };
        _heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        _heist.Lift.RequireBeat();
        _heist.Advance(0.1);
        _heist.Lift.Steal(_heist.Loot.Loots[0]);
        Assert.That(_heist.Lift.BeatLoot, Is.Not.Null);

        Deck.CountPieces(Deck.NeededPieces);
        _heist.Advance(0.1);
        Assert.That(Deck.IsChoosing, Is.False);

        _heist.Lift.AdvanceBeat(true);

        for (int i = 0; i < 100 && _heist.Lift.BeatLoot != null; i++)
        {
            _heist.Advance(0.1);
        }

        Assert.That(_heist.Lift.BeatLoot, Is.Null);
        Assert.That(Deck.IsChoosing, Is.True);
    }

    [Test]
    public void PremiumMoonPaysFinalAmountShownOnBundle()
    {
        HeistSnapshot snapshot = _heist.CreateSnapshot();
        snapshot.Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Moon, RemainingPieces = 2 } };
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { [HeistPurchase.HoleWidth] = 4 };
        _heist = HeistManager.Restore(_prices, new Random(1), snapshot);
        _heist.Advance(0.1);
        Loot moon = _heist.Loot.Loots[0];
        Assert.That(_heist.Lift.LiftMoon(), Is.EqualTo(HeistFailure.None));

        for (int i = 0; i < 1000 && !_heist.IsFinished; i++)
        {
            _heist.Card.Actives.Trigger(CardKind.Premium);
            _heist.Advance(0.1);
        }

        Assert.That(_heist.FinalAmount, Is.EqualTo(2 * _prices.Loots[(int)LootKind.Moon].PiecePrice * 2m));
        Assert.That(moon.PaidAmount, Is.EqualTo(_heist.FinalAmount));
    }

    private static bool IsActive(CardKind kind) => CardDeck.IsActive(kind);

    // 새 카드를 띄우고, 띄우기 전에 남은 자동 카드가 있었는지 돌려준다.
    private bool OpenOffer()
    {
        bool hasAutoCard = Deck.UsedSlotCount < 6 || Deck.Offer.Any(kind => !IsActive(kind));
        Deck.CountPieces(Math.Max(0, Deck.NeededPieces - Deck.BarPieces));
        Deck.Refresh();

        return hasAutoCard || Deck.Offer.Any(kind => !IsActive(kind));
    }

    private void OpenOfferWith(CardKind wanted)
    {
        Deck.Restore(new CardSnapshot { Offer = new[] { wanted } });
    }
}
