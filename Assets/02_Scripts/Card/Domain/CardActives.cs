using System;

// 고르는 순간 터지는 액티브 카드의 남은 시간과 총공격의 상대를 맡는다.
public class CardActives
{
    private readonly CardLoadout _cards;
    private readonly AntCrew _crew;
    private readonly LootTable _table;
    private double _allOutSeconds;
    private double _premiumSeconds;
    private double _whistleSeconds;

    private HeistTuning Tuning => _cards.Tuning;

    public double WalkPace => _whistleSeconds > 0d ? Tuning.WhistleSpeedRatio : 1d;

    public double BitePace => WalkPace * (_allOutSeconds > 0d ? Tuning.AllOutBiteRatio : 1d);

    public CardActives(CardLoadout cards, AntCrew crew, LootTable table)
    {
        _cards = cards;
        _crew = crew;
        _table = table;
    }

    // 남은 조각이 있는 장물이 없으면 총공격은 아무 일도 하지 않으므로 내놓지 않는다.
    public bool CanTrigger(CardKind kind) => kind != CardKind.AllOut || FindLargest() != null;

    public double GetRemainingSeconds(CardKind kind)
    {
        return kind switch
        {
            CardKind.AllOut => _allOutSeconds,
            CardKind.Premium => _premiumSeconds,
            CardKind.Whistle => _whistleSeconds,
            _ => 0d
        };
    }

    internal void Trigger(CardKind kind)
    {
        switch (kind)
        {
            case CardKind.AllOut:
                _allOutSeconds = Tuning.AllOutSeconds;
                Aim();
                break;
            case CardKind.Premium:
                _premiumSeconds = Tuning.PremiumSeconds;
                _cards.SetPriceRatio((decimal)Tuning.PremiumPriceRatio);
                break;
            case CardKind.Whistle:
                _whistleSeconds = Tuning.WhistleSeconds;
                break;
        }
    }

    internal void Advance(double seconds)
    {
        _allOutSeconds = Math.Max(0d, _allOutSeconds - seconds);
        _premiumSeconds = Math.Max(0d, _premiumSeconds - seconds);
        _whistleSeconds = Math.Max(0d, _whistleSeconds - seconds);

        if (_premiumSeconds == 0d)
        {
            _cards.SetPriceRatio(1m);
        }

        Aim();
    }

    // 달려들던 장물이 없어지거나 들리면 다음으로 많이 남은 장물로 옮긴다.
    private void Aim()
    {
        Loot rush = _cards.RushLoot;

        if (_allOutSeconds == 0d)
        {
            _cards.SetRush(null);
            return;
        }

        if (rush != null && !rush.IsBeingLifted && rush.RemainingPieces > 0)
        {
            return;
        }

        rush = FindLargest();
        _cards.SetRush(rush);

        if (rush != null)
        {
            _crew.AbandonBitesExcept(rush);
        }
    }

    private Loot FindLargest()
    {
        Loot largest = null;

        foreach (Loot loot in _table.Loots)
        {
            bool isTarget = !loot.IsBeingLifted && !loot.IsKept && loot.RemainingPieces > 0
                && !SideLoot.IsSealed(loot.Kind);

            if (isTarget && (largest == null || loot.RemainingPieces > largest.RemainingPieces))
            {
                largest = loot;
            }
        }

        return largest;
    }
}
