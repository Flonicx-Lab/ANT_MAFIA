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

    // 달은 놓지 않는다.
    public void SelectNewest(LootKind unlockedLoot)
    {
        Loot = unlockedLoot == LootKind.Moon ? LootKind.Car : unlockedLoot;
    }

    // 연 장물을 차례로 고르고 끝에서 쉰 뒤 처음으로 돌아간다.
    public void SelectNext(LootKind unlockedLoot)
    {
        if (Loot == null)
        {
            Loot = LootKind.Sugar;
            return;
        }

        bool isLast = Loot >= unlockedLoot || Loot == LootKind.Car;
        Loot = isLast ? null : Loot + 1;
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
