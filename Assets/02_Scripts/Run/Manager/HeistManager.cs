using System;
using System.Collections.Generic;
using System.Linq;

// 한 판의 기능별 Manager를 만들어 잇고, 흐르는 순서와 저장할 값을 정한다.
public class HeistManager
{
    private readonly HeistPriceTable _prices;
    private readonly LootTable _table;
    private readonly AntCrew _crew;
    private readonly HeistPurse _purse = new();
    private readonly ErrandDesk _errand = new();
    private readonly PlacingDesk _placing;
    private readonly LiftYard _lifts;
    private readonly LootLocks _locks = new();
    private readonly Turf _turf;
    private readonly HeistCards _cards;
    private readonly HeistEnding _ending = new();

    public LootManager Loot { get; }
    public LiftManager Lift { get; }
    public AntManager Ant { get; }
    public MoneyManager Money { get; }
    public ZoneManager Zone { get; }
    public ShopManager Shop { get; }
    public CardManager Card { get; }
    public bool IsFinished => _ending.IsFinished;

    // 달이 들어가며 바닥에 생긴 돈의 값이다. 이어 연 판에서는 0이다.
    public decimal FinalAmount => _ending.FinalAmount;

    // 만드는 순서와 이벤트를 잇는 순서를 바꾸면 난수와 결과가 달라진다.
    public HeistManager(HeistPriceTable prices, Random random)
    {
        _prices = prices;
        _turf = new Turf(prices.Stages);
        TributeSafe safe = new(prices);
        CrewLevels levels = new(prices.Purchases);
        BlackMarket market = new(prices.ShopItems, _turf, random);
        CrewStats stats = new(prices, levels, market, random, new CardLoadout(prices.Tuning));
        _table = new LootTable(prices.Loots, random);
        _crew = new AntCrew(prices, stats, _table);
        _placing = new PlacingDesk(prices, _locks, _table, _turf, _purse, market);
        CapoRanks capos = new(prices.Tuning, _crew, _purse);
        TurfWar war = new(_turf, _crew, stats, random);
        _lifts = new LiftYard(prices, stats, _crew, _table, OnLootArrived);
        _table.Emptied += _placing.CountTheft;
        _crew.LockBroken += OnCrewLockBroken;
        _cards = new HeistCards(prices, stats, _crew, _table, _lifts, _purse, random);
        HenchmanCrew henchmen = new(prices, stats, _table, _lifts, _cards);

        Loot = new LootManager(prices, stats, levels, _crew, _table, _locks, _placing, _errand, _lifts, _ending);
        Lift = new LiftManager(_lifts, _table, _turf, _cards, _ending);
        Ant = new AntManager(_crew, stats);
        Money = new MoneyManager(prices, stats, levels, _crew, _locks, _purse, safe, _cards, henchmen, _ending);
        Zone = new ZoneManager(_turf, war, _lifts, _purse, _ending);
        Shop = new ShopManager(levels, market, henchmen, capos, _turf, _purse, _crew, _table, _locks, _errand,
            _ending);
        Card = new CardManager(_cards);

        _table.Place(LootKind.Sugar);

        for (int i = 0; i < prices.Tuning.StartingWorkerCount; i++)
        {
            _crew.Add(ColonyAntKind.Worker, _turf.Current);
        }
    }

    // 저장한 판을 되살린다. 개미가 물고 있던 짐은 이미 바닥 돈에 들어 있고, 들던 장물은 내려놓은 상태가 된다.
    public static HeistManager Restore(HeistPriceTable prices, Random random, HeistSnapshot snapshot)
    {
        HeistManager heist = new(prices, random);
        heist.Apply(snapshot);

        return heist;
    }

    // 물고 있는 짐은 바닥 돈에 더해 담고, 이 판의 바닥 돈은 바꾸지 않는다.
    public HeistSnapshot CreateSnapshot()
    {
        return new HeistSnapshot
        {
            StageIndex = _turf.StageIndex,
            Balance = _purse.Balance,
            Cards = _cards.CreateSnapshot(),
            GroundMoney = Money.UnpaidMoney,
            Debt = _purse.Debt,
            SafeTribute = Money.Safe.Tribute,
            SafeInterest = Money.Safe.Interest,
            UnlockedLoot = _locks.Unlocked,
            OpenedSideLoots = _locks.OpenedSides.ToArray(),
            ErrandLoot = Loot.ErrandLoot,
            OwedLoot = _placing.OwedLoot,
            IsFinished = IsFinished,
            LiftedKinds = new List<LootKind>(_lifts.LiftedKinds),
            PlacedCounts = _table.Treasures.CopyCounts(),
            CountsByPurchase = Shop.Levels.CopyCounts(),
            Ants = _crew.Ants.Select(ant => ant.CreateSnapshot()).ToArray(),
            Loots = _table.Loots.Select(loot => loot.CreateSnapshot()).ToArray(),
            CountsByItem = Shop.Market.CopyCounts(),
            TheftsByLoot = new Dictionary<LootKind, int>(_placing.GoldenOrder.TheftsByLoot),
            RuleOffer = Shop.Market.FindOffer(ShopCategory.Rule),
            Henchmen = Shop.Henchmen.Hired.ToArray()
        };
    }

    public void Advance(double seconds)
    {
        // 카드를 고르는 동안에는 아무것도 흐르지 않는다.
        if (IsFinished || seconds <= 0d || _cards.Deck.IsChoosing)
        {
            return;
        }

        Loot.Advance(seconds, Zone.War.IsFighting, Money.IsBroke);
        _lifts.Step(seconds);
        _purse.DropToGround(new Money(_crew.Advance(seconds, _turf.Current)));
        _cards.Advance(seconds);
        Shop.Henchmen.Advance(seconds, _purse);
        _lifts.Advance(seconds, _turf.StageIndex);
        Zone.War.Advance(seconds);
        Money.Safe.Advance(seconds, _turf.StageIndex);

        // 달이 들어간 판은 카드가 결산을 가리고, 박자를 맞추는 동안은 카드가 박자를 끊으므로 띄우지 않는다.
        if (!IsFinished && _lifts.BeatLoot == null)
        {
            _cards.Deck.Refresh();
        }

        Money.Advance(seconds);
    }

    // 개미의 걷는 시간이 강화와 암시장 물건에 달려 있어 개미를 마지막에 되살린다.
    private void Apply(HeistSnapshot snapshot)
    {
        _purse.Restore(snapshot);
        _turf.Restore(snapshot.StageIndex);
        Money.Safe.Restore(snapshot);
        _locks.Restore(snapshot.UnlockedLoot, snapshot.OpenedSideLoots);
        _errand.Restore(snapshot.ErrandLoot, snapshot.UnlockedLoot);
        _placing.Restore(snapshot);
        _ending.Restore(snapshot.IsFinished);
        _lifts.Restore(snapshot.LiftedKinds);
        Shop.Levels.Restore(snapshot.CountsByPurchase);
        Shop.Market.Restore(snapshot);
        _table.Restore(snapshot);
        _crew.Restore(snapshot.Ants, _turf.Current);
        Shop.Capos.Restore(snapshot.Ants);
        _cards.Deck.Restore(snapshot.Cards ?? new CardSnapshot());
        Shop.Henchmen.Restore(snapshot.Henchmen);
    }

    // 가방 안의 돈은 구멍을 거치지 않고 그 자리에서 쏟아진다.
    private void OnCrewLockBroken(Loot bag)
    {
        LootSpec spec = _prices.Loots[(int)bag.Kind];
        _cards.Deck.CountPieces(spec.Pieces);
        bag.Pay(_cards.Drop(spec.Pieces * spec.PiecePrice));
        _lifts.Remember(bag.Kind);
    }

    // 통째로 든 값은 바닥 돈이 되어 주워야 한다. 달이 들어가면 판이 끝난다.
    private void OnLootArrived(Loot loot, int pieces)
    {
        _cards.Deck.CountPieces(pieces);
        loot.Pay(_cards.Drop(pieces * Loot.GetPiecePrice(loot)));

        if (loot.Kind != LootKind.Moon)
        {
            _crew.BlockHole(_prices.Loots[(int)loot.Kind].HoleBlockSeconds);
            _cards.Skills.Strike(loot, _turf.Current);
            return;
        }

        _ending.Finish(loot.PaidAmount);
        _crew.Dismiss(loot);
        _cards.Skills.Land();
        Shop.Henchmen.Land();
    }
}
