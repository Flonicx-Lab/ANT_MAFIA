using System;
using System.Collections.Generic;
using System.Linq;

// 한 판의 기능별 Manager를 만들어 잇고, 흐르는 순서와 저장할 값을 정한다.
public class HeistManager
{
    private readonly HeistWorld _world;

    public LootManager Loot { get; }
    public LiftManager Lift { get; }
    public AntManager Ant { get; }
    public MoneyManager Money { get; }
    public ZoneManager Zone { get; }
    public ShopManager Shop { get; }
    public CardManager Card { get; }
    public bool IsFinished => _world.IsFinished;

    // 달이 들어가며 바닥에 생긴 돈의 값이다. 이어 연 판에서는 0이다.
    public decimal FinalAmount => _world.FinalAmount;

    public HeistManager(HeistPriceTable prices, Random random)
    {
        _world = new HeistWorld(prices, random);
        Loot = new LootManager(_world);
        Lift = new LiftManager(_world);
        Ant = new AntManager(_world);
        Money = new MoneyManager(_world);
        Zone = new ZoneManager(_world);
        Shop = new ShopManager(_world);
        Card = new CardManager(_world);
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
            StageIndex = _world.Turf.StageIndex,
            Balance = _world.Purse.Balance,
            Cards = _world.Cards.CreateSnapshot(),
            GroundMoney = _world.UnpaidMoney,
            Debt = _world.Purse.Debt,
            SafeTribute = _world.Safe.Tribute,
            SafeInterest = _world.Safe.Interest,
            UnlockedLoot = _world.Locks.Unlocked,
            OpenedSideLoots = _world.Locks.OpenedSides.ToArray(),
            ErrandLoot = Loot.ErrandLoot,
            OwedLoot = _world.Placing.OwedLoot,
            IsFinished = IsFinished,
            LiftedKinds = new List<LootKind>(_world.Lifts.LiftedKinds),
            PlacedCounts = _world.Table.Treasures.CopyCounts(),
            CountsByPurchase = _world.Levels.CopyCounts(),
            Ants = _world.Crew.Ants.Select(ant => ant.CreateSnapshot()).ToArray(),
            Loots = _world.Table.Loots.Select(loot => loot.CreateSnapshot()).ToArray(),
            CountsByItem = _world.Market.CopyCounts(),
            TheftsByLoot = new Dictionary<LootKind, int>(_world.Placing.GoldenOrder.TheftsByLoot),
            RuleOffer = _world.Market.FindOffer(ShopCategory.Rule),
            Henchmen = _world.Henchmen.Hired.ToArray()
        };
    }

    public void Advance(double seconds)
    {
        // 카드를 고르는 동안에는 아무것도 흐르지 않는다.
        if (IsFinished || seconds <= 0d || _world.Cards.Deck.IsChoosing)
        {
            return;
        }

        Loot.Advance(seconds);
        _world.Lifts.Step(seconds);
        _world.Purse.DropToGround(new Money(_world.Crew.Advance(seconds, _world.Turf.Current)));
        _world.Cards.Advance(seconds);
        _world.Henchmen.Advance(seconds, _world.Purse);
        _world.Lifts.Advance(seconds, _world.Turf.StageIndex);
        _world.War.Advance(seconds);
        _world.Safe.Advance(seconds, _world.Turf.StageIndex);

        // 달이 들어간 판은 카드가 결산을 가리고, 박자를 맞추는 동안은 카드가 박자를 끊으므로 띄우지 않는다.
        if (!IsFinished && _world.Lifts.BeatLoot == null)
        {
            _world.Cards.Deck.Refresh();
        }

        Money.Advance(seconds);
    }

    // 개미의 걷는 시간이 강화와 암시장 물건에 달려 있어 개미를 마지막에 되살린다.
    private void Apply(HeistSnapshot snapshot)
    {
        _world.Purse.Restore(snapshot);
        _world.Turf.Restore(snapshot.StageIndex);
        _world.Safe.Restore(snapshot);
        _world.Locks.Restore(snapshot.UnlockedLoot, snapshot.OpenedSideLoots);
        _world.Errand.Restore(snapshot.ErrandLoot, snapshot.UnlockedLoot);
        _world.Placing.Restore(snapshot);
        _world.RestoreEnding(snapshot.IsFinished);
        _world.Lifts.Restore(snapshot.LiftedKinds);
        _world.Levels.Restore(snapshot.CountsByPurchase);
        _world.Market.Restore(snapshot);
        _world.Table.Restore(snapshot);
        _world.Crew.Restore(snapshot.Ants, _world.Turf.Current);
        _world.Capos.Restore(snapshot.Ants);
        _world.Cards.Deck.Restore(snapshot.Cards ?? new CardSnapshot());
        _world.Henchmen.Restore(snapshot.Henchmen);
    }
}
