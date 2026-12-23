using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 처음 통째로 옮기는 장물이 박자만큼만 나아가고, 달은 눌러야만 판을 끝내는지 확인한다.
public class HeistBeatTests
{
    private const double StepSeconds = 0.05d;

    private HeistPriceTable _prices;

    [SetUp]
    public void SetUp() => _prices = HeistTestPrices.Create();

    [Test]
    public void 박자를_맞추기_전에는_달이_들어가지_않는다()
    {
        HeistGame game = CreateMoonGame(true);
        game.LiftMoon();

        Run(game, 30d);

        Assert.IsFalse(game.IsFinished);
        Assert.IsNotNull(game.BeatLoot);
    }

    [Test]
    public void 박자를_다_맞추면_판이_끝나고_달_값은_주워야_잔액이_된다()
    {
        HeistGame game = CreateMoonGame(true);
        game.LiftMoon();

        Run(game, LiftYard.BeatLeadSeconds);
        game.AdvanceBeat(true);
        Run(game, 10d);

        Assert.IsTrue(game.IsFinished);
        Assert.AreEqual(0m, game.Balance.Amount);
        Assert.AreEqual(game.FinalAmount, game.GroundMoney.Amount);
        Assert.AreEqual(0m, game.CollectByCollector(game.FinalAmount));
        Assert.AreEqual(game.FinalAmount, game.Collect(game.FinalAmount));
        Assert.IsFalse(game.Ants.Any(ant => ant.State == AntState.Lifting));
    }

    [Test]
    public void 박자를_놓치면_처음부터_다시_든다()
    {
        HeistGame game = CreateMoonGame(true);
        game.LiftMoon();
        Loot moon = game.BeatLoot;
        Run(game, LiftYard.BeatLeadSeconds);
        game.AdvanceBeat(false);
        Run(game, 1d);

        game.RestartBeat();

        Assert.AreEqual(moon.LiftSeconds, moon.LiftRemainingSeconds, 0.0001d);
        Assert.IsTrue(game.Ants.Any(ant => ant.LiftedLoot == moon));
    }

    [Test]
    public void 부두목이_있어도_달은_저절로_들리지_않는다()
    {
        HeistGame game = CreateMoonGame(true);

        Run(game, 30d);

        Assert.IsNull(game.BeatLoot);
        Assert.IsTrue(game.Loots.Single().IsKept);
    }

    [Test]
    public void 박자로_한_번_옮긴_종류는_저장해도_다시_맞추지_않는다()
    {
        HeistGame game = CreateMoonGame(true);
        game.LiftMoon();
        Run(game, LiftYard.BeatLeadSeconds);
        game.AdvanceBeat(true);
        Run(game, 10d);

        HeistSnapshot snapshot = game.CreateSnapshot();

        CollectionAssert.AreEqual(new[] { LootKind.Moon }, snapshot.LiftedKinds);
    }

    [Test]
    public void 달은_절반이_남으면_더_뜯지_않고_들린다()
    {
        HeistGame game = CreateMoonGame(true, 400);
        Loot moon = game.Loots.Single();
        moon.TakePieces(int.MaxValue);
        game.Advance(StepSeconds);
        game.Advance(StepSeconds);
        Loot fresh = game.Loots.Single();
        fresh.TakePieces(fresh.RemainingPieces / 2 - 1);

        Assert.IsFalse(game.CanLift(fresh));

        Run(game, 600d);

        int halfPieces = _prices.Loots[(int)LootKind.Moon].Pieces / 2;
        Assert.IsTrue(fresh.IsKept);
        Assert.That(fresh.RemainingPieces, Is.InRange((halfPieces * 0.97) - 1, halfPieces));
    }

    [Test]
    public void 지켜보는_동안에는_달을_드는_개미만_움직인다()
    {
        HeistGame game = CreateMoonGame(true, 60);
        game.LiftMoon();
        Run(game, LiftYard.BeatLeadSeconds);
        ColonyAnt[] watchers = game.Ants.Where(ant => ant.State != AntState.Lifting).ToArray();
        double[] seconds = watchers.Select(ant => ant.RemainingSeconds).ToArray();

        game.IsCrewWatching = true;
        Run(game, 2d);

        Assert.That(watchers, Is.Not.Empty);
        Assert.That(watchers.Select(ant => ant.RemainingSeconds), Is.EqualTo(seconds));

        game.AdvanceBeat(true);
        Run(game, 10d);

        Assert.IsTrue(game.IsFinished);
    }

    [Test]
    public void 다리가_닿기_전에는_아무도_달을_뜯지_못하고_날개개미는_기다린다()
    {
        HeistGame game = CreateMoonGame(true, 6, 10000, ColonyAntKind.Winged);
        Loot moon = game.Loots.Single();
        moon.IsReachable = false;

        Run(game, 30d);

        Assert.AreEqual(10000, moon.RemainingPieces);
        Assert.IsTrue(game.Ants.All(ant => ant.State == AntState.Waiting));

        moon.IsReachable = true;
        Run(game, 30d);

        Assert.Less(moon.RemainingPieces, 10000);
    }

    [Test]
    public void 몸이_달에_닿지_않은_개미는_깨무는_시간이_흐르지_않는다()
    {
        HeistGame game = CreateMoonGame(true, 1, 10000);
        Loot moon = game.Loots.Single();
        ColonyAnt ant = game.Ants.Single();

        while (ant.State != AntState.Biting)
        {
            game.Advance(StepSeconds);
        }

        ant.IsOutOfReach = true;
        Run(game, 30d);

        Assert.AreEqual(AntState.Biting, ant.State);
        Assert.AreEqual(10000, moon.RemainingPieces);
    }

    [Test]
    public void 급소를_누르면_달이_크게_떨어지고_들_수_있게_되면_듣지_않는다()
    {
        HeistGame game = CreateMoonGame(true, 0, 10000);
        Loot moon = game.Loots.Single();
        int share = (int)(_prices.Loots[(int)LootKind.Moon].Pieces * _prices.Tuning.RaidPieceRatio);

        Assert.IsTrue(game.RaidMoon());
        Assert.AreEqual(10000 - share, moon.RemainingPieces);

        moon.Keep();

        Assert.IsFalse(game.RaidMoon());
        Assert.AreEqual(10000 - share, moon.RemainingPieces);
    }

    [Test]
    public void 다리가_닿기_전에는_급소를_눌러도_듣지_않는다()
    {
        HeistGame game = CreateMoonGame(true, 0, 10000);
        game.Loots.Single().IsReachable = false;

        Assert.IsFalse(game.RaidMoon());
    }

    private static void Run(HeistGame game, double seconds)
    {
        for (double elapsed = 0d; elapsed < seconds; elapsed += StepSeconds)
        {
            game.Advance(StepSeconds);
        }
    }

    // 달 열 조각만 남고 개미가 충분해 바로 들 수 있는 마지막 구역의 판이다.
    private HeistGame CreateMoonGame(bool isBeatRequired, int antCount = 30, int pieces = 10,
        ColonyAntKind kind = ColonyAntKind.Worker)
    {
        var snapshot = new HeistSnapshot
        {
            StageIndex = (int)LootKind.Moon,
            Balance = new Money(0m),
            GroundMoney = new Money(0m),
            Debt = new Money(0m),
            TheftsByLoot = new Dictionary<LootKind, int>(),
            UnlockedLoot = LootKind.Moon,
            CountsByPurchase = new Dictionary<HeistPurchase, int>
            {
                { HeistPurchase.Boss, 1 }, { HeistPurchase.HoleWidth, 4 } // 달이 굴에 걸리지 않게 한다
            },
            Ants = Enumerable.Range(0, antCount).Select(_ => new HeistAntSnapshot
            {
                Kind = kind,
                Evolution = AntEvolution.None,
                CarryCounts = new int[(int)LootKind.Moon]
            }).ToArray(),
            Loots = new[] { new HeistLootSnapshot { Kind = LootKind.Moon, RemainingPieces = pieces } },
            CountsByItem = new Dictionary<ShopItem, int>()
        };
        HeistGame game = HeistGame.Restore(_prices, new Random(1), snapshot);

        if (isBeatRequired)
        {
            game.RequireBeat();
        }

        return game;
    }
}
