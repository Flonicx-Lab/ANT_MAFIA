// 빈칸, 값, 간격을 따져 장물을 놓는다.
public class PlacingDesk
{
    private readonly HeistPriceTable _prices;
    private readonly LootLocks _locks;
    private readonly LootTable _table;
    private readonly Turf _turf;
    private readonly HeistPurse _purse;
    private readonly BlackMarket _market;
    private readonly FreeLootDesk _freeLoot = new();
    private double _waitSeconds;

    public GoldenOrder GoldenOrder { get; }
    public LootKind? OwedLoot => _freeLoot.Owed;
    public bool IsTooSoon => _waitSeconds > 0d;

    // 달을 연 뒤에는 남은 장물만 치우고 모두가 달에 매달려야 판이 끝난다.
    public bool IsClosed => _locks.Unlocked == LootKind.Moon;

    // 거저 놓을 장물이 밀려 있으면 그 자리를 비워 둔다. 자리가 모자란 동안은 음수다.
    public int FreeCells => _turf.Current.Cells - _table.UsedCells
        - (_freeLoot.Owed.HasValue ? _prices.Loots[(int)_freeLoot.Owed].Cells : 0);

    public PlacingDesk(HeistPriceTable prices, LootLocks locks, LootTable table, Turf turf, HeistPurse purse,
        BlackMarket market)
    {
        _prices = prices;
        _locks = locks;
        _table = table;
        _turf = turf;
        _purse = purse;
        _market = market;
        GoldenOrder = new GoldenOrder(prices.Tuning.TheftsToGold);
    }

    internal void Restore(HeistSnapshot snapshot)
    {
        GoldenOrder.Restore(snapshot.TheftsByLoot);
        _freeLoot.Restore(snapshot.OwedLoot);
    }

    internal void Advance(double seconds) => _waitSeconds -= seconds;

    public bool HasRoom(LootKind kind) => !IsClosed && _prices.Loots[(int)kind].Cells <= FreeCells;

    // 특수한 물건은 종류마다 하나만 놓는다.
    public bool IsAlreadyPlaced(LootKind kind) => SideLoot.IsSide(kind) && _table.Find(kind) != null;

    // 돈이 모자랄 때 외상으로 하나 놓을 수 있다. 갚기 전에는 또 놓지 못한다.
    public bool CanPlaceOnCredit(LootKind kind)
    {
        return !IsClosed && _market.GetCount(ShopItem.Ledger) > 0 && !_purse.HasDebt
            && !_purse.Balance.CanAfford(new Money(_prices.Loots[(int)kind].PlaceCost));
    }

    // 막 연 원래 장물의 첫 하나는 거저 놓는다.
    internal HeistFailure OpenNext()
    {
        HeistFailure failure = _locks.CheckNext(_turf.StageIndex);

        if (failure != HeistFailure.None)
        {
            return failure;
        }

        if (!_purse.TryPay(new Money(_prices.Loots[(int)_locks.Unlocked + 1].OpenCost)))
        {
            return HeistFailure.NotEnoughMoney;
        }

        _locks.OpenNext();
        _freeLoot.Owe(_locks.Unlocked);
        PlaceFree(false);

        return HeistFailure.None;
    }

    // 첫 하나를 거저 놓을 자리가 있어야 연다.
    internal HeistFailure OpenSide(LootKind kind)
    {
        HeistFailure failure = _locks.CheckSide(kind);

        if (failure != HeistFailure.None)
        {
            return failure;
        }

        if (!HasRoom(kind))
        {
            return HeistFailure.NotEnoughSpace;
        }

        if (!_purse.TryPay(new Money(_prices.Loots[(int)kind].OpenCost)))
        {
            return HeistFailure.NotEnoughMoney;
        }

        _locks.OpenSide(kind);
        _table.Place(kind);

        return HeistFailure.None;
    }

    // 달은 열면 저절로 놓이므로 여기서 놓지 않는다.
    internal HeistFailure Place(LootKind kind, bool isOnCredit, bool isTooSoon)
    {
        HeistFailure failure = CheckPlace(kind, isTooSoon);

        if (failure != HeistFailure.None)
        {
            return failure;
        }

        Money cost = new(_prices.Loots[(int)kind].PlaceCost);

        if (isOnCredit)
        {
            _purse.Borrow(cost);
        }
        else if (!_purse.TryPay(cost))
        {
            return HeistFailure.NotEnoughMoney;
        }

        _table.Place(kind, GoldenOrder.TryTakeGold(kind));
        _waitSeconds = _prices.Tuning.PlaceIntervalSeconds;

        return HeistFailure.None;
    }

    // 할 수 있는 것이 없는 판에는 각설탕 하나를 거저 준다.
    internal void PlaceFree(bool isStranded)
    {
        _freeLoot.OweMissingMoon(_locks.Unlocked, _table);

        if (_freeLoot.Owed.HasValue && FreeCells >= 0)
        {
            _table.Place(_freeLoot.Owed.Value);
            _freeLoot.Settle(_locks.Unlocked);
        }
        else if (isStranded)
        {
            _table.Place(LootKind.Sugar);
        }
    }

    // 뜯어 없애도 통째로 들어도 센다.
    internal void CountTheft(LootKind kind)
    {
        if (kind < LootKind.Moon && _market.GetCount(ShopItem.GoldenOrder) > 0)
        {
            GoldenOrder.AddTheft(kind);
        }
    }

    private HeistFailure CheckPlace(LootKind kind, bool isTooSoon)
    {
        if (IsClosed || !_locks.IsOpen(kind))
        {
            return IsClosed ? HeistFailure.PlacingClosed : HeistFailure.NotUnlocked;
        }

        if (isTooSoon)
        {
            return HeistFailure.PlacingTooSoon;
        }

        if (IsAlreadyPlaced(kind))
        {
            return HeistFailure.AlreadyPlaced;
        }

        return HasRoom(kind) ? HeistFailure.None : HeistFailure.NotEnoughSpace;
    }
}
