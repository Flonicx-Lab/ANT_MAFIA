using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 달 구역에서 산 네 주인이 저마다 다른 일로 달을 돕는지 확인한다.
public class HenchmanTests
{
    private const double StepSeconds = 0.05d;
    private const int MoonPieces = 40000; // 온전하지도, 들 만큼 가볍지도 않다

    private static readonly Henchman[] s_everyone = (Henchman[])Enum.GetValues(typeof(Henchman));

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp() => _prices = HeistTestPrices.Create();

    [Test]
    public void NobodyIsSoldBeforeMoonIsPlaced()
    {
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.Balance = new Money(9000000m);
        HeistManager heist = HeistManager.Restore(_prices, new Random(1), snapshot);

        Assert.That(s_everyone.Select(heist.Shop.Hire), Is.All.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(9000000m));
    }

    [Test]
    public void EachIsPaidForOnlyOnce()
    {
        HeistManager heist = CreateMoonGame();
        decimal total = s_everyone.Sum(henchman => heist.Shop.Henchmen.GetCost(henchman).Amount);
        decimal held = heist.Money.Balance.Amount;

        Assert.That(s_everyone.Select(heist.Shop.Hire), Is.All.EqualTo(HeistFailure.None));
        Assert.That(s_everyone.Select(heist.Shop.Hire), Is.All.EqualTo(HeistFailure.MaxReached));
        Assert.That(heist.Money.Balance.Amount, Is.EqualTo(held - total));
    }

    [Test]
    public void PoorPlayerCannotHire()
    {
        HeistManager heist = CreateMoonGame(money: 1m);

        Assert.That(s_everyone.Select(heist.Shop.Hire), Is.All.EqualTo(HeistFailure.NotEnoughMoney));
        Assert.That(heist.Shop.Henchmen.Hired, Is.Empty);
    }

    // 조각을 뗀 순간에는 돈이 없고, 저장하면 나르던 값까지 남는다.
    [TestCase(Henchman.Fly, HenchmanCrew.FlyFlightSeconds)]
    [TestCase(Henchman.Mantis, HenchmanCrew.ChunkFlightSeconds)]
    public void TornPieceBecomesMoneyOnlyAtHole(Henchman henchman, double flightSeconds)
    {
        HeistManager heist = CreateMoonGame();
        heist.Shop.Hire(henchman);
        RunUntilStrike(heist, henchman);

        Assert.That(heist.Loot.Loots.Single().RemainingPieces, Is.LessThan(MoonPieces));
        Assert.That(heist.Money.GroundMoney.Amount, Is.Zero);
        Assert.That(heist.CreateSnapshot().GroundMoney.Amount, Is.GreaterThan(0m));

        Run(heist, flightSeconds - (StepSeconds * 2d));
        Assert.That(heist.Money.GroundMoney.Amount, Is.Zero);

        Run(heist, StepSeconds * 3d);
        Assert.That(heist.Money.GroundMoney.Amount, Is.GreaterThan(0m));
    }

    [Test]
    public void MantisTearsMoreAtOnceThanFly()
    {
        Assert.That(MeasureBite(Henchman.Mantis), Is.GreaterThan(MeasureBite(Henchman.Fly) * 2));
    }

    // 산 뒤로 떨어진 돈에서만, 찾아낸 돈은 빼고 센다.
    [Test]
    public void RoachFindsFifthOfDroppedMoney()
    {
        HeistManager heist = CreateMoonGame();
        heist.Shop.Hire(Henchman.Mantis);
        Run(heist, 10d);
        decimal searched = heist.Money.DroppedAmount;
        int foundCount = 0;
        Assert.That(searched, Is.GreaterThan(0m));
        heist.Shop.Henchmen.Found += amount =>
        {
            Assert.That(amount, Is.EqualTo((heist.Money.DroppedAmount - amount - searched) * 0.2m).Within(0.01m));
            searched = heist.Money.DroppedAmount;
            foundCount += amount > 0m ? 1 : 0;
        };

        heist.Shop.Hire(Henchman.Roach);
        Run(heist, 20d);

        Assert.That(foundCount, Is.GreaterThan(2));
    }

    [Test]
    public void StagLetsAntsLiftHeavierMoon()
    {
        int pieces = (int)(_prices.Loots[(int)LootKind.Moon].Pieces * 0.6d);
        HeistManager alone = CreateMoonGame(pieces);
        HeistManager helped = CreateMoonGame(pieces);
        helped.Shop.Hire(Henchman.Stag);
        Run(alone, 12d);
        Run(helped, 12d);

        Assert.That(alone.Lift.CanLift(alone.Loot.Loots.Single()), Is.False);
        Assert.That(helped.Lift.CanLift(helped.Loot.Loots.Single()), Is.True);
    }

    // 떠받치기 전에 저장해도 산 만큼은 돌아온다.
    [Test]
    public void ReopenedStagStillHoldsMoonUp()
    {
        HeistManager heist = CreateMoonGame((int)(_prices.Loots[(int)LootKind.Moon].Pieces * 0.6d));
        heist.Shop.Hire(Henchman.Stag);
        HeistManager reopened = HeistManager.Restore(_prices, new Random(1), heist.CreateSnapshot());

        Assert.That(reopened.Shop.Henchmen.Hired, Is.EqualTo(new[] { Henchman.Stag }));
        Assert.That(reopened.Lift.CanLift(reopened.Loot.Loots.Single()), Is.True);
    }

    [Test]
    public void EveryoneStopsWhenMoonCanBeLifted()
    {
        HeistManager heist = CreateMoonGame();
        s_everyone.ToList().ForEach(henchman => heist.Shop.Hire(henchman));
        Run(heist, 6d);
        Loot moon = heist.Loot.Loots.Single();
        moon.Keep();
        Run(heist, 5d);
        int pieces = moon.RemainingPieces;
        Run(heist, 5d);

        Assert.That(s_everyone.Select(henchman => heist.Shop.Henchmen.FindJob(henchman).IsWorking), Is.All.False);
        Assert.That(moon.RemainingPieces, Is.EqualTo(pieces));
    }

    [Test]
    public void NobodyWorksBeforeBridgeReachesMoon()
    {
        HeistManager heist = CreateMoonGame();
        heist.Loot.Loots.Single().IsReachable = false;
        heist.Shop.Hire(Henchman.Mantis);
        Run(heist, 10d);

        Assert.That(heist.Loot.Loots.Single().RemainingPieces, Is.EqualTo(MoonPieces));
    }

    [Test]
    public void LastPieceIsLeftForPlayer()
    {
        HeistManager heist = CreateMoonGame(3);
        heist.Shop.Hire(Henchman.Mantis);
        Run(heist, 12d);

        Assert.That(heist.Loot.Loots.Single().RemainingPieces, Is.EqualTo(1));
    }

    private int MeasureBite(Henchman henchman)
    {
        HeistManager heist = CreateMoonGame();
        heist.Shop.Hire(henchman);
        RunUntilStrike(heist, henchman);

        return MoonPieces - heist.Loot.Loots.Single().RemainingPieces;
    }

    private static void RunUntilStrike(HeistManager heist, Henchman henchman)
    {
        for (int i = 0; i < 200 && heist.Shop.Henchmen.FindJob(henchman).StrikeCount == 0; i++)
        {
            Step(heist);
        }
    }

    // 카드를 고르는 동안에는 시간이 멈추므로 바로 고른다.
    private static void Step(HeistManager heist)
    {
        CardDeck deck = heist.Card.Deck;

        while (deck.IsChoosing)
        {
            deck.Pick(deck.Offer[0]);
        }

        heist.Advance(StepSeconds);
    }

    private static void Run(HeistManager heist, double seconds)
    {
        for (double elapsed = 0d; elapsed < seconds; elapsed += StepSeconds)
        {
            Step(heist);
        }
    }

    // 개미가 뜯지 않아 부하가 한 일만 보이는 달 구역이다. 드는 힘은 장수개미 마흔 마리만큼 있다.
    private HeistManager CreateMoonGame(int pieces = MoonPieces, decimal money = 9000000m)
    {
        _prices.Loots[(int)LootKind.Moon].BiteSeconds = 100000d;
        HeistSnapshot snapshot = new HeistManager(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = (int)LootKind.Moon;
        snapshot.UnlockedLoot = LootKind.Moon;
        snapshot.Balance = new Money(money);
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.HoleWidth, 4 } };
        snapshot.Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Moon, RemainingPieces = pieces } };
        snapshot.Ants = Enumerable.Range(0, 80).Select(_ => new HeistAntSnapshot
        {
            Kind = ColonyAntKind.Soldier, CarryCounts = new int[(int)LootKind.Moon]
        }).ToArray();

        return HeistManager.Restore(_prices, new Random(1), snapshot);
    }
}
