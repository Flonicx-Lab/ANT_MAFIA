using System;
using System.Linq;

// 한 판의 규칙 물건을 만들어 잇고, 장물이 들어온 일을 처리하며, 판이 끝났는지 든다.
public class HeistWorld
{
    public HeistPriceTable Prices { get; }
    public CrewStats Stats { get; }
    public CrewLevels Levels { get; }
    public AntCrew Crew { get; }
    public CapoRanks Capos { get; }
    public LootTable Table { get; }
    public LootLocks Locks { get; } = new();
    public PlacingDesk Placing { get; }
    public ErrandDesk Errand { get; } = new();
    public LiftYard Lifts { get; }
    public HeistPurse Purse { get; } = new();
    public TributeSafe Safe { get; }
    public Turf Turf { get; }
    public TurfWar War { get; }
    public BlackMarket Market { get; }
    public HeistCards Cards { get; }
    public HenchmanCrew Henchmen { get; }
    public bool IsFinished { get; private set; }

    // 달이 들어가며 바닥에 생긴 돈의 값이다. 이어 연 판에서는 0이다.
    public decimal FinalAmount { get; private set; }

    // 구멍에 들어갔거나 들어가는 중이어서 곧 주울 돈이다.
    public Money UnpaidMoney => Purse.GroundMoney.Add(
        new Money(Cards.Skills.FlyingAmount + Henchmen.FlyingAmount + Crew.CarriedAmount));

    // 일할 장물도, 들어올 돈도, 각설탕을 놓을 돈도 없어 아무것도 할 수 없는 판이다. 들지 못하는 병은 일이 아니다.
    // 싸우는 동안에는 들 개미가 없을 뿐이라 막힌 판으로 보지 않는다.
    public bool IsStranded => !Placing.IsClosed && !War.IsFighting
        && Table.Loots.All(IsOutOfReach) && UnpaidMoney.Amount == 0m
        && !CanPay(new Money(Prices.Loots[(int)LootKind.Sugar].PlaceCost)) && !CanPlaceOnCredit(LootKind.Sugar);

    // 만드는 순서와 이벤트를 잇는 순서를 바꾸면 난수와 결과가 달라진다.
    public HeistWorld(HeistPriceTable prices, Random random)
    {
        Prices = prices;
        Turf = new Turf(prices.Stages);
        Safe = new TributeSafe(prices);
        Levels = new CrewLevels(prices.Purchases);
        Market = new BlackMarket(prices.ShopItems, Turf, random);
        Stats = new CrewStats(prices, Levels, Market, random, new CardLoadout(prices.Tuning));
        Table = new LootTable(prices.Loots, random);
        Crew = new AntCrew(prices, Stats, Table);
        Placing = new PlacingDesk(prices, Locks, Table, Turf, Purse, Market);
        Capos = new CapoRanks(prices.Tuning, Crew, Purse);
        War = new TurfWar(Turf, Crew, Stats, random);
        Lifts = new LiftYard(prices, Stats, Crew, Table, OnLootArrived);
        Table.Emptied += Placing.CountTheft;
        Crew.LockBroken += OnCrewLockBroken;
        Cards = new HeistCards(prices, Stats, Crew, Table, Lifts, Purse, random);
        Cards.Deck.CanOffer = CanOffer;
        Henchmen = new HenchmanCrew(prices, Stats, Table, Lifts, Cards);
        Table.Place(LootKind.Sugar);

        for (int i = 0; i < prices.Tuning.StartingWorkerCount; i++)
        {
            Crew.Add(ColonyAntKind.Worker, Turf.Current);
        }
    }

    // 걸린 달은 다른 장물보다 급하다. 굴을 넓혀야 판이 끝난다.
    public bool IsMoonJammed => Table.Find(LootKind.Moon) is { IsJammed: true };

    // 달이 굴에 걸려 판이 멈추지 않게, 굴을 다 넓힌 뒤에야 달을 연다.
    public bool NeedsWiderHole(LootKind kind) => kind == LootKind.Moon && !Stats.FitsHole(kind);

    public decimal GetPiecePrice(Loot loot) => Stats.CalculatePiecePrice(loot, Prices.Loots[(int)loot.Kind]);

    public bool CanPay(Money cost) => !IsFinished && Purse.Balance.CanAfford(cost);

    public bool CanPlaceOnCredit(LootKind kind) => !IsFinished && Placing.CanPlaceOnCredit(kind);

    // 달이 구멍에 걸리면 더 벌 길이 없다. 넓힐 돈이 모자라면 있는 돈만 받아 판이 막히지 않게 한다.
    public Money GetCost(HeistPurchase purchase)
    {
        Money cost = Levels.GetCost(purchase);
        bool isLastResort = purchase == HeistPurchase.HoleWidth && !Purse.Balance.CanAfford(cost) && IsMoonJammed;

        return isLastResort ? Purse.Balance : cost;
    }

    internal void RestoreEnding(bool isFinished) => IsFinished = isFinished;

    // 호령할 간부가 없는 지휘와, 맞설 주인이 없는 카드는 골라도 할 일이 없다.
    private bool CanOffer(CardKind kind)
    {
        return kind switch
        {
            CardKind.Command => Capos.Count > 0,
            CardKind.Loyalty or CardKind.FirstAid or CardKind.BackDeal => Turf.Next != null,
            _ => true
        };
    }

    private bool IsOutOfReach(Loot loot)
    {
        bool isStuckWhole = SideLoot.IsWholeOnly(loot.Kind) && !loot.IsBeingLifted
            && !(Lifts.CanLift(loot) && Stats.FitsHole(loot.Kind));

        return loot.IsJammed || isStuckWhole;
    }

    // 가방 안의 돈은 구멍을 거치지 않고 그 자리에서 쏟아진다.
    private void OnCrewLockBroken(Loot bag)
    {
        LootSpec spec = Prices.Loots[(int)bag.Kind];
        Cards.Deck.CountPieces(spec.Pieces);
        bag.Pay(Cards.Drop(spec.Pieces * spec.PiecePrice));
        Lifts.Remember(bag.Kind);
    }

    // 통째로 든 값은 바닥 돈이 되어 주워야 한다. 달이 들어가면 판이 끝난다.
    private void OnLootArrived(Loot loot, int pieces)
    {
        Cards.Deck.CountPieces(pieces);
        loot.Pay(Cards.Drop(pieces * GetPiecePrice(loot)));

        if (loot.Kind != LootKind.Moon)
        {
            Crew.BlockHole(Prices.Loots[(int)loot.Kind].HoleBlockSeconds);
            Cards.Skills.Strike(loot, Turf.Current);
            return;
        }

        FinalAmount = loot.PaidAmount;
        IsFinished = true;
        Crew.Dismiss(loot);
        Cards.Skills.Land();
        Henchmen.Land();
    }
}
