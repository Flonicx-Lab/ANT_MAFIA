using System;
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

        // 화면에 보이는 값과 내는 값이 같도록 센트를 없앤다.
        return new Money(Math.Round(cost, MidpointRounding.AwayFromZero));
    }

    public HeistFailure CheckOffer(HeistPurchase purchase, int stageIndex)
    {
        if (GetCount(purchase) >= _specsByPurchase[purchase].MaxCount)
        {
            return HeistFailure.MaxReached;
        }

        bool isOpen = IsTraineeHired(purchase) && stageIndex >= FindOpenStageIndex(purchase);

        return isOpen ? HeistFailure.None : HeistFailure.NotUnlocked;
    }

    // 다음 하나를 살 수 있게 되는 구역이다. 최대까지 샀으면 뜻이 없다.
    public int FindOpenStageIndex(HeistPurchase purchase)
    {
        PurchaseSpec spec = _specsByPurchase[purchase];

        return spec.StageIndex + (GetCount(purchase) / spec.CountPerStage);
    }

    // 훈련은 그 개미를 처음 산 뒤에만 판다. 훈련이 아니면 늘 참이다.
    public bool IsTraineeHired(HeistPurchase purchase)
    {
        HeistPurchase? trainee = FindTrainee(purchase);

        return trainee == null || GetCount(trainee.Value) > 0;
    }

    // 뜯는 개미가 훈련한 횟수다. 일개미는 훈련이 없다.
    public int CountTrainings(ColonyAntKind kind)
    {
        return kind switch
        {
            ColonyAntKind.Soldier => GetCappedCount(HeistPurchase.SoldierTraining),
            ColonyAntKind.Winged => GetCappedCount(HeistPurchase.WingedTraining),
            _ => 0
        };
    }

    // 훈련이 아니면 null이다.
    public static HeistPurchase? FindTrainee(HeistPurchase purchase)
    {
        return purchase switch
        {
            HeistPurchase.SoldierTraining => HeistPurchase.Soldier,
            HeistPurchase.WingedTraining => HeistPurchase.Winged,
            HeistPurchase.CollectorTraining => HeistPurchase.Collector,
            HeistPurchase.HoneyPotTraining => HeistPurchase.HoneyPot,
            _ => null
        };
    }

    public Dictionary<HeistPurchase, int> CopyCounts() => new(_countsByPurchase);

    internal void Restore(IReadOnlyDictionary<HeistPurchase, int> countsByPurchase)
    {
        _countsByPurchase.Clear();

        foreach (KeyValuePair<HeistPurchase, int> pair in countsByPurchase)
        {
            _countsByPurchase.Add(pair.Key, pair.Value);
        }
    }

    // 하나 더 산 셈으로 재고 되돌린다. 값표의 숫자가 산 뒤의 계산과 갈라지지 않게 같은 식을 쓴다.
    public double MeasureAfter(HeistPurchase purchase, Func<double> measure)
    {
        int count = GetCount(purchase);
        _countsByPurchase[purchase] = count + 1;

        try
        {
            return measure();
        }
        finally
        {
            _countsByPurchase[purchase] = count;
        }
    }

    // 지금 가격표의 최대까지만 센다. 최대가 더 높던 때에 산 판을 열면 산 수가 이보다 많다.
    public int GetCappedCount(HeistPurchase purchase) => Math.Min(GetCount(purchase), _specsByPurchase[purchase].MaxCount);

    internal void Add(HeistPurchase purchase) => _countsByPurchase[purchase] = GetCount(purchase) + 1;
}
