using System.Collections.Generic;

// 심부름꾼이 놓을 장물과 쉬는 시간을 기억하고, 유저의 손이 먼저 놓도록 차례를 양보한다.
public class ErrandDesk
{
    private bool _isYielding;
    private double _restSeconds;
    private double _restedSeconds;

    // null이면 쉰다.
    public LootKind? Loot { get; private set; }
    public int PlacedCount { get; private set; }

    // 다음 장물을 얼마나 준비했는지다. 1이면 다 준비했다.
    public double ReadyRatio => _restedSeconds < _restSeconds ? _restedSeconds / _restSeconds : 1d;

    // 손은 심부름꾼이 방금 놓은 뒤에도 기다리지 않는다.
    public bool HasPlacedLast { get; private set; }

    internal void Select(LootKind? kind) => Loot = kind;

    // 특수한 물건은 하나만 놓여 심부름꾼이 멈춘다. 그것을 맡긴 옛 저장은 원래 장물로 바꾼다.
    internal void Restore(LootKind? kind, LootKind unlockedLoot)
    {
        if (kind.HasValue && SideLoot.IsSide(kind.Value))
        {
            SelectNewest(unlockedLoot);
            return;
        }

        Loot = kind;
    }

    // 달은 놓지 않는다.
    internal void SelectNewest(LootKind unlockedLoot)
    {
        Loot = unlockedLoot == LootKind.Moon ? LootKind.Car : unlockedLoot;
    }

    // 맡길 수 있는 장물을 차례로 고르고 끝에서 쉰 뒤 처음으로 돌아간다.
    internal void SelectNext(List<LootKind> kinds)
    {
        int next = Loot == null ? 0 : kinds.IndexOf(Loot.Value) + 1;
        Loot = next < kinds.Count ? kinds[next] : null;
    }

    // 손이 자리나 간격 때문에 놓지 못했으면 다음 차례를 손에 넘긴다.
    internal void FollowHand(HeistFailure failure)
    {
        _isYielding = failure != HeistFailure.None;
        HasPlacedLast &= _isYielding;
    }

    // 단계를 올리면 쉬던 중이라도 새 시간으로 쉰다. 처음 산 때는 바로 놓는다.
    internal void Rest(double seconds, double restSeconds)
    {
        _restedSeconds += seconds;
        _restSeconds = PlacedCount == 0 ? 0d : restSeconds;
    }

    // 양보는 한 번이다. 손을 떼면 바로 다시 일한다.
    internal bool TryTakeTurn()
    {
        bool canPlace = !_isYielding && Loot.HasValue && ReadyRatio >= 1d;
        _isYielding = false;

        return canPlace;
    }

    internal void CountPlacement()
    {
        PlacedCount++;
        _restedSeconds = 0d;
        HasPlacedLast = true;
    }
}
