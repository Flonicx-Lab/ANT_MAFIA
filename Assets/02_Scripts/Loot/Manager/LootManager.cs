using System.Collections.Generic;
using System.Linq;

// 장물을 열고 놓는 일과 심부름꾼에게 맡기는 일을 한다.
public class LootManager
{
    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly CrewLevels _levels;
    private readonly AntCrew _crew;
    private readonly LootTable _table;
    private readonly LootLocks _locks;
    private readonly PlacingDesk _placing;
    private readonly ErrandDesk _errand;
    private readonly LiftYard _lifts;
    private readonly HeistEnding _ending;

    public IReadOnlyList<Loot> Loots => _table.Loots;
    public LootKind UnlockedLoot => _locks.Unlocked;
    public LootKind? ErrandLoot => IsPlacingClosed ? null : _errand.Loot;
    public bool IsPlacingClosed => _placing.IsClosed;

    // 화면은 이 횟수가 늘면 직원을 움직인다. 저장하지 않는다.
    public int ErrandPlacedCount => _errand.PlacedCount;
    public double ErrandReadyRatio => _errand.ReadyRatio;
    public int FreeCells => _placing.FreeCells;

    public LootManager(HeistPriceTable prices, CrewStats stats, CrewLevels levels, AntCrew crew, LootTable table,
        LootLocks locks, PlacingDesk placing, ErrandDesk errand, LiftYard lifts, HeistEnding ending)
    {
        _prices = prices;
        _stats = stats;
        _levels = levels;
        _crew = crew;
        _table = table;
        _locks = locks;
        _placing = placing;
        _errand = errand;
        _lifts = lifts;
        _ending = ending;
    }

    public bool IsLootOpen(LootKind kind) => _locks.IsOpen(kind);

    public bool IsAlreadyPlaced(LootKind kind) => _placing.IsAlreadyPlaced(kind);

    public bool HasRoom(LootKind kind) => _placing.HasRoom(kind);

    public bool CanPlaceOnCredit(LootKind kind) => !_ending.IsFinished && _placing.CanPlaceOnCredit(kind);

    public decimal GetPiecePrice(Loot loot) => _stats.CalculatePiecePrice(loot, _prices.Loots[(int)loot.Kind]);

    public HeistFailure PlaceLoot(LootKind kind)
    {
        bool isTooSoon = _placing.IsTooSoon && !_errand.HasPlacedLast;
        HeistFailure failure = Place(kind, CanPlaceOnCredit(kind), isTooSoon);
        _errand.FollowHand(failure);

        return failure;
    }

    public HeistFailure UnlockNextLoot() => _ending.IsFinished ? HeistFailure.RunFinished : _placing.OpenNext();

    public HeistFailure OpenSideLoot(LootKind kind)
    {
        return _ending.IsFinished ? HeistFailure.RunFinished : _placing.OpenSide(kind);
    }

    // null이면 심부름꾼이 아무것도 놓지 않는다.
    public void SelectErrandLoot(LootKind? kind) => _errand.Select(kind);

    // 맡길 수 있는 다음 장물로 바꾼다. 끝에는 쉬기가 있다.
    public void SelectNextErrandLoot() => _errand.SelectNext(_locks.ListErrandLoots());

    internal void Advance(double seconds, bool isFighting, bool isBroke)
    {
        _placing.Advance(seconds);
        _placing.PlaceFree(IsStranded(isFighting, isBroke));
        RunErrand(seconds);
    }

    // 일할 장물도, 들어올 돈도, 각설탕을 놓을 돈도 없어 아무것도 할 수 없는 판이다. 들지 못하는 병은 일이 아니다.
    // 싸우는 동안에는 들 개미가 없을 뿐이라 막힌 판으로 보지 않는다.
    private bool IsStranded(bool isFighting, bool isBroke)
    {
        return !IsPlacingClosed && !isFighting && isBroke
            && _table.Loots.All(IsOutOfReach) && !CanPlaceOnCredit(LootKind.Sugar);
    }

    private bool IsOutOfReach(Loot loot)
    {
        bool isStuckWhole = SideLoot.IsWholeOnly(loot.Kind) && !loot.IsBeingLifted
            && !(_lifts.CanLift(loot) && _stats.FitsHole(loot.Kind));

        return loot.IsJammed || isStuckWhole;
    }

    private void RunErrand(double seconds)
    {
        int level = _levels.GetCount(HeistPurchase.Errand);

        if (IsPlacingClosed || level == 0)
        {
            return;
        }

        _errand.Rest(seconds, _stats.CalculateErrandRestSeconds(level));

        if (!_errand.TryTakeTurn() || _table.CountBiteSpots() >= _crew.Ants.Count)
        {
            return;
        }

        // 빚은 유저가 눌러서만 생긴다.
        if (Place(ErrandLoot.Value, false, _placing.IsTooSoon) == HeistFailure.None)
        {
            _errand.CountPlacement();
        }
    }

    private HeistFailure Place(LootKind kind, bool isOnCredit, bool isTooSoon)
    {
        return _ending.IsFinished ? HeistFailure.RunFinished : _placing.Place(kind, isOnCredit, isTooSoon);
    }
}
