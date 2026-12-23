// 자동 플레이어가 살까 고려하는 것 하나로, 개미·강화이거나 암시장 칸이다. 둘 다 비면 간부 승진이다.
public readonly struct HeistWish
{
    public HeistPurchase? Purchase { get; }
    public ShopCategory? Category { get; }

    // 모형에서 이 암시장 물건을 사기 시작하는, 연 장물 번호다.
    public LootKind EarliestLoot { get; }
    public ShopItem? Item { get; }

    public HeistWish(HeistPurchase purchase)
    {
        Purchase = purchase;
        Category = null;
        EarliestLoot = LootKind.Sugar;
        Item = null;
    }

    public HeistWish(ShopCategory category, ShopItem? item, LootKind earliestLoot)
    {
        Purchase = null;
        Category = category;
        Item = item;
        EarliestLoot = earliestLoot;
    }
}
