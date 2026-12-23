using System.Collections.Generic;

// 심부름꾼이 놓을 장물을 기억하고, 유저의 손이 먼저 놓도록 차례를 양보한다.
public class ErrandDesk
{
    private bool _isYielding;

    // null이면 쉰다.
    public LootKind? Loot { get; private set; }
    public int PlacedCount { get; private set; }

    // 손은 심부름꾼이 방금 놓은 뒤에도 기다리지 않는다.
    public bool HasPlacedLast { get; private set; }

    public void Select(LootKind? kind) => Loot = kind;

    // 특수한 물건은 하나만 놓여 심부름꾼이 멈춘다. 그것을 맡긴 옛 저장은 원래 장물로 바꾼다.
    public void Restore(LootKind? kind, LootKind unlockedLoot)
    {
        if (kind.HasValue && SideLoot.IsSide(kind.Value))
        {
            SelectNewest(unlockedLoot);
            return;
        }

        Loot = kind;
    }

    // 달은 놓지 않는다.
    public void SelectNewest(LootKind unlockedLoot)
    {
        Loot = unlockedLoot == LootKind.Moon ? LootKind.Car : unlockedLoot;
    }

    // 맡길 수 있는 장물을 차례로 고르고 끝에서 쉰 뒤 처음으로 돌아간다.
    public void SelectNext(List<LootKind> kinds)
    {
        int next = Loot == null ? 0 : kinds.IndexOf(Loot.Value) + 1;
        Loot = next < kinds.Count ? kinds[next] : null;
    }

    // 손이 자리나 간격 때문에 놓지 못했으면 다음 차례를 손에 넘긴다.
    public void FollowHand(HeistFailure failure)
    {
        _isYielding = failure != HeistFailure.None;
        HasPlacedLast &= _isYielding;
    }

    // 양보는 한 번이다. 손을 떼면 바로 다시 일한다.
    public bool TryTakeTurn()
    {
        bool canPlace = !_isYielding && Loot.HasValue;
        _isYielding = false;

        return canPlace;
    }

    public void CountPlacement()
    {
        PlacedCount++;
        HasPlacedLast = true;
    }
}
