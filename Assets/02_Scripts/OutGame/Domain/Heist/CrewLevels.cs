using System.Collections.Generic;

// 개미, 강화, 직원을 몇 번 샀는지 세고 다음 가격을 계산한다.
public class CrewLevels
{
    private readonly IReadOnlyDictionary<HeistPurchase, PurchaseSpec> _specsByPurchase;
    private readonly Dictionary<HeistPurchase, int> _countsByPurchase = new();

    public CrewLevels(IReadOnlyDictionary<HeistPurchase, PurchaseSpec> specsByPurchase)
    {
        _specsByPurchase = specsByPurchase;
    }

    public int GetCount(HeistPurchase purchase) => _countsByPurchase.GetValueOrDefault(purchase);

    public Money GetCost(HeistPurchase purchase)
    {
        PurchaseSpec spec = _specsByPurchase[purchase];
        decimal cost = spec.FirstCost;

        for (int i = 0; i < GetCount(purchase); i++)
        {
            cost *= spec.CostGrowth;
        }

        return new Money(cost);
    }

    public HeistFailure CheckOffer(HeistPurchase purchase, int stageIndex)
    {
        PurchaseSpec spec = _specsByPurchase[purchase];

        if (stageIndex < spec.StageIndex)
        {
            return HeistFailure.NotUnlocked;
        }

        return GetCount(purchase) < spec.MaxCount ? HeistFailure.None : HeistFailure.MaxReached;
    }

    public Dictionary<HeistPurchase, int> CopyCounts() => new(_countsByPurchase);

    public void Restore(IReadOnlyDictionary<HeistPurchase, int> countsByPurchase)
    {
        _countsByPurchase.Clear();

        foreach (KeyValuePair<HeistPurchase, int> pair in countsByPurchase)
        {
            _countsByPurchase.Add(pair.Key, pair.Value);
        }
    }

    public void Add(HeistPurchase purchase) => _countsByPurchase[purchase] = GetCount(purchase) + 1;
}
