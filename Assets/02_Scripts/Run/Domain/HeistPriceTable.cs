using System.Collections.Generic;

// 새 엔진이 쓰는 기획 값 전부다. Stages라는 이름은 서버의 판 끝내기 함수가 길이를 읽으므로 바꾸지 않는다.
public class HeistPriceTable
{
    public IReadOnlyList<StageSpec> Stages { get; set; }
    public IReadOnlyList<LootSpec> Loots { get; set; }
    public IReadOnlyDictionary<HeistPurchase, PurchaseSpec> Purchases { get; set; }
    public IReadOnlyList<ShopItemSpec> ShopItems { get; set; }
    public HeistTuning Tuning { get; set; }
    public HenchmanTuning Henchmen { get; set; } = new();
}
