using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// 단계가 넘어갈 때 고를 카드를 내고, 고른 카드의 효과 비율을 기억한다.
public class CardDeck
{
    private const int PercentRange = 100;
    private const int OfferedCardCount = 3;
    private const int CommonCardPercent = 65;
    private const int RareCardPercent = 30;

    // 판매 추첨과 같은 난수를 써야 같은 씨앗에서 같은 판이 나온다.
    private readonly Random _random;
    private readonly Dictionary<CardAbility, Card> _cardsByAbility = new();
    private readonly List<Card> _pendingCards = new();

    // 단계가 넘어간 직후 고를 수 있는 카드다. 고르거나 고를 카드가 없으면 비어 있다.
    public IReadOnlyList<Card> PendingCards => _pendingCards;

    public CardDeck(Random random, IEnumerable<Card> pickedCards)
    {
        _random = random;

        foreach (Card card in pickedCards)
        {
            if (!_cardsByAbility.TryAdd(card.Ability, card))
            {
                throw new InvalidDataException($"저장된 카드의 능력이 겹칩니다: {card.Ability}");
            }
        }
    }

    public List<Card> CreatePickedCards() => _cardsByAbility.Values.ToList();

    public decimal GetRate(CardAbility ability)
    {
        return _cardsByAbility.TryGetValue(ability, out Card card) ? card.Rate : 0m;
    }

    // 이미 고른 능력은 다시 나오지 않는다. 능력 순서대로 남은 만큼만 내고, 카드마다 등급을 따로 추첨한다.
    public void Offer()
    {
        _pendingCards.Clear();

        foreach (CardAbility ability in Enum.GetValues(typeof(CardAbility)))
        {
            bool isOfferable = ability != CardAbility.None && !_cardsByAbility.ContainsKey(ability);

            if (isOfferable && _pendingCards.Count < OfferedCardCount)
            {
                _pendingCards.Add(new Card(ability, RollGrade()));
            }
        }
    }

    // 고른 카드는 곧바로 한 번 반영되고 남은 카드는 사라진다. 두 번 불러도 둘째는 거절한다.
    public CommandFailure Pick(int index)
    {
        if (_pendingCards.Count == 0)
        {
            return CommandFailure.NoCardOffer;
        }

        if (index < 0 || index >= _pendingCards.Count)
        {
            return CommandFailure.CardNotOffered;
        }

        Card card = _pendingCards[index];
        _cardsByAbility.Add(card.Ability, card);
        _pendingCards.Clear();

        return CommandFailure.None;
    }

    private AntGrade RollGrade()
    {
        int percentRoll = _random.Next(PercentRange);

        if (percentRoll < CommonCardPercent)
        {
            return AntGrade.Common;
        }

        return percentRoll < CommonCardPercent + RareCardPercent ? AntGrade.Rare : AntGrade.Legendary;
    }
}
