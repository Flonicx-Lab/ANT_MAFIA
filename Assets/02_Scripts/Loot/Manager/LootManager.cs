using System.Collections.Generic;
using System.Linq;

// 장물을 열고 놓는 일과 심부름꾼에게 맡기는 일을 한다.
public class LootManager
{
    private readonly HeistWorld _world;

    public IReadOnlyList<Loot> Loots => _world.Table.Loots;
    public LootKind UnlockedLoot => _world.Locks.Unlocked;
    public LootKind? ErrandLoot => IsPlacingClosed ? null : _world.Errand.Loot;
    public bool IsPlacingClosed => _world.Placing.IsClosed;

    // 화면은 이 횟수가 늘면 직원을 움직인다. 저장하지 않는다.
    public int ErrandPlacedCount => _world.Errand.PlacedCount;
    public double ErrandReadyRatio => _world.Errand.ReadyRatio;
    public int FreeCells => _world.Placing.FreeCells;

    public LootManager(HeistWorld world)
    {
        _world = world;
    }

    public bool IsLootOpen(LootKind kind) => _world.Locks.IsOpen(kind);

    public bool IsAlreadyPlaced(LootKind kind) => _world.Placing.IsAlreadyPlaced(kind);

    public bool HasRoom(LootKind kind) => _world.Placing.HasRoom(kind);

    public bool CanPlaceOnCredit(LootKind kind) => _world.CanPlaceOnCredit(kind);

    public decimal GetPiecePrice(Loot loot) => _world.GetPiecePrice(loot);

    public HeistFailure PlaceLoot(LootKind kind)
    {
        bool isTooSoon = _world.Placing.IsTooSoon && !_world.Errand.HasPlacedLast;
        HeistFailure failure = Place(kind, CanPlaceOnCredit(kind), isTooSoon);
        _world.Errand.FollowHand(failure);

        return failure;
    }

    public bool NeedsWiderHole(LootKind kind) => _world.NeedsWiderHole(kind);

    public HeistFailure UnlockNextLoot()
    {
        if (_world.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        return NeedsWiderHole(UnlockedLoot + 1) ? HeistFailure.NotUnlocked : _world.Placing.OpenNext();
    }

    public HeistFailure OpenSideLoot(LootKind kind)
    {
        return _world.IsFinished ? HeistFailure.RunFinished : _world.Placing.OpenSide(kind);
    }

    // 화면이 놓을 자리를 정하면 규칙도 그 자리를 안다.
    public void StandAt(Loot loot, float x, float y) => loot.StandAt(x, y);

    // 화면의 다리가 다 놓여야 개미가 장물에 닿는다.
    public void SetReachable(Loot loot, bool isReachable) => loot.IsReachable = isReachable;

    // null이면 심부름꾼이 아무것도 놓지 않는다.
    public void SelectErrandLoot(LootKind? kind) => _world.Errand.Select(kind);

    // 맡길 수 있는 다음 장물로 바꾼다. 끝에는 쉬기가 있다.
    public void SelectNextErrandLoot() => _world.Errand.SelectNext(_world.Locks.ListErrandLoots());

    internal void Advance(double seconds)
    {
        _world.Placing.Advance(seconds);
        _world.Placing.PlaceFree(_world.IsStranded);
        RunErrand(seconds);
    }

    private void RunErrand(double seconds)
    {
        int level = _world.Levels.GetCount(HeistPurchase.Errand);

        if (IsPlacingClosed || level == 0)
        {
            return;
        }

        _world.Errand.Rest(seconds, _world.Stats.CalculateErrandRestSeconds(level));

        if (!_world.Errand.TryTakeTurn() || _world.Table.CountBiteSpots() >= _world.Crew.Ants.Count)
        {
            return;
        }

        // 빚은 유저가 눌러서만 생긴다.
        if (Place(ErrandLoot.Value, false, _world.Placing.IsTooSoon) == HeistFailure.None)
        {
            _world.Errand.CountPlacement();
        }
    }

    private HeistFailure Place(LootKind kind, bool isOnCredit, bool isTooSoon)
    {
        return _world.IsFinished ? HeistFailure.RunFinished : _world.Placing.Place(kind, isOnCredit, isTooSoon);
    }
}
