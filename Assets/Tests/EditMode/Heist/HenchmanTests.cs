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
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = 4;
        snapshot.UnlockedLoot = LootKind.Car;
        snapshot.Balance = new Money(9000000m);
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        Assert.That(s_everyone.Select(game.Hire), Is.All.EqualTo(HeistFailure.NotUnlocked));
        Assert.That(game.Balance.Amount, Is.EqualTo(9000000m));
    }

    [Test]
    public void EachIsPaidForOnlyOnce()
    {
        HeistGame game = CreateMoonGame();
        decimal total = s_everyone.Sum(henchman => game.Henchmen.GetCost(henchman).Amount);
        decimal held = game.Balance.Amount;

        Assert.That(s_everyone.Select(game.Hire), Is.All.EqualTo(HeistFailure.None));
        Assert.That(s_everyone.Select(game.Hire), Is.All.EqualTo(HeistFailure.MaxReached));
        Assert.That(game.Balance.Amount, Is.EqualTo(held - total));
    }

    [Test]
    public void PoorPlayerCannotHire()
    {
        HeistGame game = CreateMoonGame(money: 1m);

        Assert.That(s_everyone.Select(game.Hire), Is.All.EqualTo(HeistFailure.NotEnoughMoney));
        Assert.That(game.Henchmen.Hired, Is.Empty);
    }

    // 조각을 뗀 순간에는 돈이 없고, 저장하면 나르던 값까지 남는다.
    [TestCase(Henchman.Fly, HenchmanCrew.FlyFlightSeconds)]
    [TestCase(Henchman.Mantis, HenchmanCrew.ChunkFlightSeconds)]
    public void TornPieceBecomesMoneyOnlyAtHole(Henchman henchman, double flightSeconds)
    {
        HeistGame game = CreateMoonGame();
        game.Hire(henchman);
        RunUntilStrike(game, henchman);

        Assert.That(game.Loots.Single().RemainingPieces, Is.LessThan(MoonPieces));
        Assert.That(game.GroundMoney.Amount, Is.Zero);
        Assert.That(game.CreateSnapshot().GroundMoney.Amount, Is.GreaterThan(0m));

        Run(game, flightSeconds - (StepSeconds * 2d));
        Assert.That(game.GroundMoney.Amount, Is.Zero);

        Run(game, StepSeconds * 3d);
        Assert.That(game.GroundMoney.Amount, Is.GreaterThan(0m));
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
        HeistGame game = CreateMoonGame();
        game.Hire(Henchman.Mantis);
        Run(game, 10d);
        decimal searched = game.DroppedAmount;
        int foundCount = 0;
        Assert.That(searched, Is.GreaterThan(0m));
        game.Henchmen.Found += amount =>
        {
            Assert.That(amount, Is.EqualTo((game.DroppedAmount - amount - searched) * 0.2m).Within(0.01m));
            searched = game.DroppedAmount;
            foundCount += amount > 0m ? 1 : 0;
        };

        game.Hire(Henchman.Roach);
        Run(game, 20d);

        Assert.That(foundCount, Is.GreaterThan(2));
    }

    [Test]
    public void StagLetsAntsLiftHeavierMoon()
    {
        int pieces = (int)(_prices.Loots[(int)LootKind.Moon].Pieces * 0.6d);
        HeistGame alone = CreateMoonGame(pieces);
        HeistGame helped = CreateMoonGame(pieces);
        helped.Hire(Henchman.Stag);
        Run(alone, 12d);
        Run(helped, 12d);

        Assert.That(alone.CanLift(alone.Loots.Single()), Is.False);
        Assert.That(helped.CanLift(helped.Loots.Single()), Is.True);
    }

    // 떠받치기 전에 저장해도 산 만큼은 돌아온다.
    [Test]
    public void ReopenedStagStillHoldsMoonUp()
    {
        HeistGame game = CreateMoonGame((int)(_prices.Loots[(int)LootKind.Moon].Pieces * 0.6d));
        game.Hire(Henchman.Stag);
        HeistGame reopened = HeistGame.Restore(_prices, new Random(1), game.CreateSnapshot());

        Assert.That(reopened.Henchmen.Hired, Is.EqualTo(new[] { Henchman.Stag }));
        Assert.That(reopened.CanLift(reopened.Loots.Single()), Is.True);
    }

    [Test]
    public void EveryoneStopsWhenMoonCanBeLifted()
    {
        HeistGame game = CreateMoonGame();
        s_everyone.ToList().ForEach(henchman => game.Hire(henchman));
        Run(game, 6d);
        Loot moon = game.Loots.Single();
        moon.Keep();
        Run(game, 5d);
        int pieces = moon.RemainingPieces;
        Run(game, 5d);

        Assert.That(s_everyone.Select(henchman => game.Henchmen.FindJob(henchman).IsWorking), Is.All.False);
        Assert.That(moon.RemainingPieces, Is.EqualTo(pieces));
    }

    [Test]
    public void NobodyWorksBeforeBridgeReachesMoon()
    {
        HeistGame game = CreateMoonGame();
        game.Loots.Single().IsReachable = false;
        game.Hire(Henchman.Mantis);
        Run(game, 10d);

        Assert.That(game.Loots.Single().RemainingPieces, Is.EqualTo(MoonPieces));
    }

    [Test]
    public void LastPieceIsLeftForPlayer()
    {
        HeistGame game = CreateMoonGame(3);
        game.Hire(Henchman.Mantis);
        Run(game, 12d);

        Assert.That(game.Loots.Single().RemainingPieces, Is.EqualTo(1));
    }

    private int MeasureBite(Henchman henchman)
    {
        HeistGame game = CreateMoonGame();
        game.Hire(henchman);
        RunUntilStrike(game, henchman);

        return MoonPieces - game.Loots.Single().RemainingPieces;
    }

    private static void RunUntilStrike(HeistGame game, Henchman henchman)
    {
        for (int i = 0; i < 200 && game.Henchmen.FindJob(henchman).StrikeCount == 0; i++)
        {
            Step(game);
        }
    }

    // 카드를 고르는 동안에는 시간이 멈추므로 바로 고른다.
    private static void Step(HeistGame game)
    {
        CardDeck deck = game.Cards.Deck;

        while (deck.IsChoosing)
        {
            deck.Pick(deck.Offer[0]);
        }

        game.Advance(StepSeconds);
    }

    private static void Run(HeistGame game, double seconds)
    {
        for (double elapsed = 0d; elapsed < seconds; elapsed += StepSeconds)
        {
            Step(game);
        }
    }

    // 개미가 뜯지 않아 부하가 한 일만 보이는 달 구역이다. 드는 힘은 장수개미 마흔 마리만큼 있다.
    private HeistGame CreateMoonGame(int pieces = MoonPieces, decimal money = 9000000m)
    {
        _prices.Loots[(int)LootKind.Moon].BiteSeconds = 100000d;
        HeistSnapshot snapshot = new HeistGame(_prices, new Random(1)).CreateSnapshot();
        snapshot.StageIndex = (int)LootKind.Moon;
        snapshot.UnlockedLoot = LootKind.Moon;
        snapshot.Balance = new Money(money);
        snapshot.CountsByPurchase = new Dictionary<HeistPurchase, int> { { HeistPurchase.HoleWidth, 4 } };
        snapshot.Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Moon, RemainingPieces = pieces } };
        snapshot.Ants = Enumerable.Range(0, 80).Select(_ => new HeistAntSnapshot
        {
            Kind = ColonyAntKind.Soldier, CarryCounts = new int[(int)LootKind.Moon]
        }).ToArray();

        return HeistGame.Restore(_prices, new Random(1), snapshot);
    }
}
