using System;

// 카드를 고르고 미루는 일을 카드 묶음에 시킨다.
public class CardManager
{
    private readonly HeistCards _cards;

    // 바닥의 돈을 모두 쓸어 담았다. 값은 들어온 돈이다.
    public event Action<decimal> Swept
    {
        add => _cards.Swept += value;
        remove => _cards.Swept -= value;
    }

    public CardLoadout Loadout => _cards.Loadout;
    public CardActives Actives => _cards.Actives;
    public CardDeck Deck => _cards.Deck;
    public CardSkills Skills => _cards.Skills;

    public CardManager(HeistCards cards)
    {
        _cards = cards;
    }

    public bool Pick(CardKind kind) => Deck.Pick(kind);

    public bool Reroll() => Deck.Reroll();

    public void Hold() => Deck.Hold();

    public void Release() => Deck.Release();
}
