using System;
using System.Collections.Generic;

// 암시장의 진열 순서와 산 물건, 장비를 찬 개미 유형을 기억한다.
public class BlackMarket
{
    private readonly IReadOnlyList<ShopItemSpec> _specs;
    private readonly Random _random;
    private readonly Dictionary<ShopItem, int> _countsByItem = new();
    private readonly Dictionary<ColonyAntKind, ShopItem> _equipmentByKind = new();
    private ShopItemSpec _ruleOffer;

    public IReadOnlyDictionary<ColonyAntKind, ShopItem> EquipmentByKind => _equipmentByKind;

    public BlackMarket(IReadOnlyList<ShopItemSpec> specs, Random random)
    {
        _specs = specs;
        _random = random;
        DrawRule();
    }

    public int GetCount(ShopItem item) => _countsByItem.GetValueOrDefault(item);

    public Dictionary<ShopItem, int> CopyCounts() => new(_countsByItem);

    public bool HasEquipment(ColonyAntKind kind, ShopItem item) => FindEquipment(kind) == item;

    // 그 유형이 찬 장비다. 맨몸이면 null이다.
    public ShopItem? FindEquipment(ColonyAntKind kind)
    {
        return _equipmentByKind.TryGetValue(kind, out ShopItem item) ? item : null;
    }

    // 장비를 일개미, 장수개미, 날개개미 순으로 다음 유형에 옮긴다. 그 유형이 이미 찼으면 서로 바꾼다.
    // 옮길 장비가 없으면 거짓이다.
    public bool TryMoveEquipment(ColonyAntKind from)
    {
        if (!_equipmentByKind.Remove(from, out ShopItem moved))
        {
            return false;
        }

        int kindCount = Enum.GetValues(typeof(ColonyAntKind)).Length;
        var to = (ColonyAntKind)(((int)from + 1) % kindCount);

        if (_equipmentByKind.TryGetValue(to, out ShopItem swapped))
        {
            _equipmentByKind[from] = swapped;
        }

        _equipmentByKind[to] = moved;

        return true;
    }

    // 다음에 사는 장비를 찰 유형이다. 모두 찼으면 null이다.
    public ColonyAntKind? FindUnequippedKind()
    {
        foreach (ColonyAntKind kind in Enum.GetValues(typeof(ColonyAntKind)))
        {
            if (!_equipmentByKind.ContainsKey(kind))
            {
                return kind;
            }
        }

        return null;
    }

    // 다 팔린 종류는 null이다.
    public ShopItem? FindOffer(ShopCategory category) => FindOfferSpec(category)?.Item;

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
    public void Restore(HeistSnapshot snapshot)
    {
        _countsByItem.Clear();
        _equipmentByKind.Clear();

        foreach (KeyValuePair<ShopItem, int> pair in snapshot.CountsByItem)
        {
            _countsByItem.Add(pair.Key, pair.Value);
        }

        foreach (KeyValuePair<ColonyAntKind, ShopItem> pair in snapshot.EquipmentByKind)
        {
            _equipmentByKind.Add(pair.Key, pair.Value);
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

    public void Take(ShopCategory category)
    {
        ShopItem item = FindOfferSpec(category).Item;
        _countsByItem[item] = GetCount(item) + 1;

        if (category == ShopCategory.Equipment)
        {
            Equip(item);
        }

        if (category == ShopCategory.Rule)
        {
            DrawRule();
        }
    }

    private ShopItemSpec FindOfferSpec(ShopCategory category)
    {
        if (category == ShopCategory.Rule)
        {
            return _ruleOffer;
        }

        foreach (ShopItemSpec spec in _specs)
        {
            if (spec.Category == category && GetCount(spec.Item) < spec.MaxCount)
            {
                return spec;
            }
        }

        return null;
    }

    // 규칙 칸은 순서 없이 남은 것 가운데 하나를 뽑는다. 방금 산 흥정도 다시 나올 수 있다.
    private void DrawRule()
    {
        List<ShopItemSpec> remaining = new();

        foreach (ShopItemSpec spec in _specs)
        {
            if (spec.Category == ShopCategory.Rule && GetCount(spec.Item) < spec.MaxCount)
            {
                remaining.Add(spec);
            }
        }

        _ruleOffer = remaining.Count == 0 ? null : remaining[_random.Next(remaining.Count)];
    }

    private void Equip(ShopItem item)
    {
        ColonyAntKind? kind = FindUnequippedKind();

        if (kind.HasValue)
        {
            _equipmentByKind.Add(kind.Value, item);
        }
    }
}
