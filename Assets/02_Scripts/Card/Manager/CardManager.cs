using System;

// 카드를 고르고 미루는 일을 카드 묶음에 시킨다.
public class CardManager
{
    private readonly HeistWorld _world;

    // 바닥의 돈을 모두 쓸어 담았다. 값은 들어온 돈이다.
    public event Action<decimal> Swept
    {
        add => _world.Cards.Swept += value;
        remove => _world.Cards.Swept -= value;
    }

    public CardLoadout Loadout => _world.Cards.Loadout;
    public CardActives Actives => _world.Cards.Actives;
    public CardDeck Deck => _world.Cards.Deck;
    public CardSkills Skills => _world.Cards.Skills;

    // 밑장 빼기를 샀고, 이번에 아직 다시 뽑지 않았다.
    public bool CanReroll => !Deck.IsRerollUsed && _world.Market.GetCount(ShopItem.BottomDeal) > 0;

    public CardManager(HeistWorld world)
    {
        _world = world;
    }

    public bool Pick(CardKind kind) => Deck.Pick(kind);

    public bool Reroll() => CanReroll && Deck.Reroll();

    public void Hold() => Deck.Hold();

    public void Release() => Deck.Release();
}
