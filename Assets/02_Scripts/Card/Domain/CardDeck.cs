using System;
using System.Collections.Generic;

// 조각으로 차는 막대, 카드 세 장 뽑기, 고르기, 진화 조건을 맡는다.
public class CardDeck
{
    private const int OfferSize = 3;
    private const int CardsPerGroup = 6;

    private readonly CardLoadout _cards;
    private readonly CardActives _actives;
    private readonly Random _random;
    private readonly List<CardKind> _offer = new();
    private bool _isHeld;

    public int BarPieces { get; private set; }
    public int PickCount { get; private set; }
    public bool IsRerollUsed { get; private set; }

    // 저장할 것이 바뀔 때마다 오른다.
    public int Revision { get; private set; }

    public IReadOnlyList<CardKind> Offer => _offer;
    public bool IsChoosing => _offer.Count > 0;

    public int NeededPieces
    {
        get
        {
            double growth = Math.Pow(_cards.Tuning.CardPieceGrowth, PickCount);

            return (int)Math.Round(_cards.Tuning.CardFirstPieces * growth, MidpointRounding.AwayFromZero);
        }
    }

    // 진화는 스킬의 칸을 바꿔 끼우므로 스킬과 짝만 칸을 차지한다.
    public int UsedSlotCount
    {
        get
        {
            int count = 0;

            foreach (CardKind kind in _cards.Cards)
            {
                count += UsesSlot(kind) ? 1 : 0;
            }

            return count;
        }
    }

    // 지금 골라도 할 일이 있는 카드인지다. 없는 카드는 내놓지 않는다.
    public Func<CardKind, bool> CanOffer { private get; set; } = _ => true;

    public CardDeck(CardLoadout cards, CardActives actives, Random random)
    {
        _cards = cards;
        _actives = actives;
        _random = random;
    }

    public static bool IsActive(CardKind kind) => kind is >= CardKind.AllOut and <= CardKind.Whistle;

    public static bool IsEvolution(CardKind kind) => kind is >= CardKind.EndlessMarch and <= CardKind.ChainHeist;

    public static bool UsesSlot(CardKind kind) => !IsActive(kind) && !IsEvolution(kind);

    internal void CountPieces(int pieces) => BarPieces += pieces;

    // 구역을 여는 장면이 끊기지 않게, 다시 풀 때까지 카드를 띄우지 않는다. 막대는 계속 찬다. 저장하지 않는다.
    internal void Hold() => _isHeld = true;

    internal void Release() => _isHeld = false;

    // 막대가 찼으면 카드를 띄운다. 남은 조각은 다음 막대로 넘어간다.
    internal void Refresh()
    {
        if (_isHeld || IsChoosing || BarPieces < NeededPieces)
        {
            return;
        }

        BarPieces -= NeededPieces;
        IsRerollUsed = false;
        Draw();
    }

    // 떠 있는 카드만 고를 수 있어 두 번 불려도 한 번만 반영된다.
    internal bool Pick(CardKind kind)
    {
        if (!_offer.Contains(kind))
        {
            return false;
        }

        _offer.Clear();
        PickCount++;
        Revision++;

        if (IsActive(kind))
        {
            _actives.Trigger(kind);
        }
        else
        {
            _cards.Add(kind);
        }

        Refresh();

        return true;
    }

    // 밑장 빼기를 샀는지는 부르는 쪽이 확인한다. 카드 화면마다 한 번이다.
    internal bool Reroll()
    {
        if (!IsChoosing || IsRerollUsed)
        {
            return false;
        }

        IsRerollUsed = true;
        Draw();

        return true;
    }

    // 이 카드를 고르면 진화가 이어지는, 이미 가진 짝이다. 없으면 null이다.
    public CardKind? FindOwnedMate(CardKind kind)
    {
        if (kind > CardKind.Might)
        {
            return null;
        }

        CardKind mate = kind <= CardKind.Domino ? kind + CardsPerGroup : kind - CardsPerGroup;

        return _cards.Has(mate) ? mate : null;
    }

    public CardSnapshot CreateSnapshot()
    {
        return new CardSnapshot
        {
            BarPieces = BarPieces,
            PickCount = PickCount,
            Cards = new List<CardKind>(_cards.Cards),
            Synergies = new List<SynergyKind>(_cards.Synergies),
            Offer = new List<CardKind>(_offer),
            IsRerollUsed = IsRerollUsed
        };
    }

    internal void Restore(CardSnapshot snapshot)
    {
        BarPieces = snapshot.BarPieces;
        PickCount = snapshot.PickCount;
        IsRerollUsed = snapshot.IsRerollUsed;
        _offer.Clear();
        _offer.AddRange(snapshot.Offer);

        foreach (CardKind kind in snapshot.Cards)
        {
            _cards.Add(kind);
        }

        foreach (SynergyKind synergy in snapshot.Synergies)
        {
            _cards.Activate(synergy);
        }
    }

    // 진화가 있으면 한 장은 진화다. 자동 카드가 남아 있는 동안 액티브는 한 장까지만 섞는다.
    private void Draw()
    {
        _offer.Clear();
        Revision++;
        List<CardKind> evolutions = ListEvolutions();
        List<CardKind> pool = ListNewCards();
        bool hasAutoCard = evolutions.Count > 0 || pool.Count > 0;

        if (evolutions.Count > 0)
        {
            _offer.Add(evolutions[_random.Next(evolutions.Count)]);
        }

        for (CardKind kind = CardKind.AllOut; kind <= CardKind.Whistle; kind++)
        {
            if (_actives.CanTrigger(kind))
            {
                pool.Add(kind);
            }
        }

        while (_offer.Count < OfferSize && pool.Count > 0)
        {
            CardKind picked = pool[_random.Next(pool.Count)];
            pool.Remove(picked);
            _offer.Add(picked);

            if (hasAutoCard && IsActive(picked))
            {
                pool.RemoveAll(IsActive);
            }
        }
    }

    private List<CardKind> ListEvolutions()
    {
        List<CardKind> evolutions = new();

        for (CardKind skill = CardKind.Charge; skill <= CardKind.Domino; skill++)
        {
            CardKind evolution = skill + (CardsPerGroup * 2);

            if (_cards.Has(skill) && _cards.Has(skill + CardsPerGroup) && !_cards.Has(evolution))
            {
                evolutions.Add(evolution);
            }
        }

        return evolutions;
    }

    // 가진 카드는 다시 나오지 않고, 칸이 다 차면 새 스킬과 짝은 나오지 않는다.
    private List<CardKind> ListNewCards()
    {
        List<CardKind> cards = new();

        if (UsedSlotCount >= _cards.Tuning.CardSlotCount)
        {
            return cards;
        }

        for (CardKind kind = CardKind.Charge; kind <= CardKind.BackDeal; kind++)
        {
            if (UsesSlot(kind) && !_cards.Has(kind) && CanOffer(kind))
            {
                cards.Add(kind);
            }
        }

        return cards;
    }
}
