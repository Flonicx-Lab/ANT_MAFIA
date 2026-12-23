using System;

// 한 판의 카드를 묶어, 조각과 돈이 오가는 곳에 잇는다.
public class HeistCards
{
    private readonly HeistPurse _purse;

    public CardLoadout Loadout { get; }
    public CardActives Actives { get; }
    public CardDeck Deck { get; }
    public CardSkills Skills { get; }

    // 바닥의 돈을 모두 쓸어 담았다. 값은 들어온 돈이다.
    public event Action<decimal> Swept;

    public HeistCards(HeistPriceTable prices, CrewStats stats, AntCrew crew, LootTable table, LiftYard lifts,
        HeistPurse purse, Random random)
    {
        _purse = purse;
        Loadout = stats.Cards;
        Actives = new CardActives(Loadout, crew, table);
        Deck = new CardDeck(Loadout, Actives, random);
        Skills = new CardSkills(prices, stats, crew, table, lifts);
        Skills.Arrived += OnSkillsArrived;
        Skills.Swept += OnSkillsSwept;
        crew.Delivered += Deck.CountPieces;
    }

    // 구멍에 들어온 돈을 웃돈까지 붙여 바닥에 놓고 놓은 값을 돌려준다.
    internal decimal Drop(decimal amount)
    {
        decimal paid = amount * Loadout.PriceRatio;
        _purse.DropToGround(new Money(paid));

        return paid;
    }

    internal void Advance(double seconds)
    {
        Actives.Advance(seconds);
        Skills.Advance(seconds, Actives);
    }

    public CardSnapshot CreateSnapshot() => Deck.CreateSnapshot();

    private void OnSkillsArrived(decimal amount, int pieces)
    {
        _purse.DropToGround(new Money(amount * Loadout.PriceRatio));
        Deck.CountPieces(pieces);
    }

    private void OnSkillsSwept()
    {
        decimal collected = _purse.PickUp(_purse.GroundMoney.Amount, Loadout.PickupMoneyRatio);
        Swept?.Invoke(collected * Loadout.PickupMoneyRatio);
    }
}
