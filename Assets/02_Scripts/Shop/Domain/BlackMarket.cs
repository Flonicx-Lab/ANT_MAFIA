using System;
using System.Collections.Generic;

// 암시장의 진열 순서와 산 물건을 기억한다. 장비는 사면 모든 개미가 찬다.
public class BlackMarket
{
    private readonly IReadOnlyList<ShopItemSpec> _specs;
    private readonly Turf _turf;
    private readonly Random _random;
    private readonly Dictionary<ShopItem, int> _countsByItem = new();
    private ShopItemSpec _ruleOffer;

    public BlackMarket(IReadOnlyList<ShopItemSpec> specs, Turf turf, Random random)
    {
        _specs = specs;
        _turf = turf;
        _random = random;
        DrawRule();
    }

    public int GetCount(ShopItem item) => _countsByItem.GetValueOrDefault(item);

    // 지금 가격표의 최대까지만 센다. 최대가 더 높던 때에 산 판을 열면 산 수가 이보다 많다.
    public int GetCappedCount(ShopItem item)
    {
        int count = GetCount(item);

        foreach (ShopItemSpec spec in _specs)
        {
            if (spec.Item == item)
            {
                return Math.Min(count, spec.MaxCount);
            }
        }

        return count;
    }

    public Dictionary<ShopItem, int> CopyCounts() => new(_countsByItem);

    // 다 팔렸거나 아직 팔지 않는 종류는 null이다.
    public ShopItem? FindOffer(ShopCategory category) => FindOfferSpec(category)?.Item;

    // 지금 살 것이 없는 종류가 다음 물건을 파는 구역이다. 다 팔렸으면 null이다.
    public int? FindNextStageIndex(ShopCategory category)
    {
        int? next = null;

        foreach (ShopItemSpec spec in _specs)
        {
            bool isWaiting = spec.Category == category && GetCount(spec.Item) < spec.MaxCount
                && spec.StageIndex > _turf.StageIndex;

            if (isWaiting && (next == null || spec.StageIndex < next))
            {
                next = spec.StageIndex;
            }
        }

        return next;
    }

    public Money GetCost(ShopCategory category)
    {
        ShopItemSpec spec = FindOfferSpec(category);
        decimal cost = spec.FirstCost;

        for (int i = 0; i < GetCount(spec.Item); i++)
        {
            cost *= spec.CostGrowth;
        }

        return new Money(cost);
    }

    // 저장된 규칙을 지금 가격표에서 팔 수 없으면 새로 뽑는다.
    internal void Restore(HeistSnapshot snapshot)
    {
        _countsByItem.Clear();

        foreach (KeyValuePair<ShopItem, int> pair in snapshot.CountsByItem)
        {
            _countsByItem.Add(pair.Key, pair.Value);
        }

        _ruleOffer = null;

        foreach (ShopItemSpec spec in _specs)
        {
            if (spec.Category == ShopCategory.Rule && spec.Item == snapshot.RuleOffer
                && GetCount(spec.Item) < spec.MaxCount)
            {
                _ruleOffer = spec;
            }
        }

        if (_ruleOffer == null)
        {
            DrawRule();
        }
    }

    // 하나 더 산 셈으로 재고 되돌린다.
    public double MeasureAfter(ShopItem item, Func<double> measure)
    {
        int count = GetCount(item);
        _countsByItem[item] = count + 1;

        try
        {
            return measure();
        }
        finally
        {
            _countsByItem[item] = count;
        }
    }

    internal void Take(ShopCategory category)
    {
        ShopItem item = FindOfferSpec(category).Item;
        _countsByItem[item] = GetCount(item) + 1;

        if (category == ShopCategory.Rule)
        {
            DrawRule();
        }
    }

    private ShopItemSpec FindOfferSpec(ShopCategory category)
    {
        if (category == ShopCategory.Rule)
        {
            return _ruleOffer != null && _ruleOffer.StageIndex <= _turf.StageIndex ? _ruleOffer : null;
        }

        foreach (ShopItemSpec spec in _specs)
        {
            if (spec.Category == category && spec.StageIndex <= _turf.StageIndex
                && GetCount(spec.Item) < spec.MaxCount)
            {
                return spec;
            }
        }

        return null;
    }

    // 규칙 칸은 지금 팔 수 있는 것 가운데 하나를 뽑는다. 없으면 가장 먼저 열릴 것을 걸어 둔다.
    // 방금 산 흥정도 다시 나올 수 있다.
    private void DrawRule()
    {
        List<ShopItemSpec> remaining = new();
        int nearest = Math.Max(_turf.StageIndex, FindNearestRuleStage());

        foreach (ShopItemSpec spec in _specs)
        {
            if (spec.Category == ShopCategory.Rule && GetCount(spec.Item) < spec.MaxCount
                && spec.StageIndex <= nearest)
            {
                remaining.Add(spec);
            }
        }

        _ruleOffer = remaining.Count == 0 ? null : remaining[_random.Next(remaining.Count)];
    }

    // 다 팔렸으면 0이다.
    private int FindNearestRuleStage()
    {
        int? nearest = null;

        foreach (ShopItemSpec spec in _specs)
        {
            bool isLeft = spec.Category == ShopCategory.Rule && GetCount(spec.Item) < spec.MaxCount;

            if (isLeft && (nearest == null || spec.StageIndex < nearest))
            {
                nearest = spec.StageIndex;
            }
        }

        return nearest ?? 0;
    }
}
