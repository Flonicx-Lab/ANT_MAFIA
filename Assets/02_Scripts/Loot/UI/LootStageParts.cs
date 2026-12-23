using UnityEngine;

// 장물 화면의 목록이 쓰는 장면의 부품을 묶어 넘긴다.
public class LootStageParts
{
    public Transform Parent { get; set; }
    public LootBiteView[] Prefabs { get; set; } // LootKind 순서다
    public HeistPriceTable Prices { get; set; }
    public Transform[] Spots { get; set; }
    public LootPlacement Placement { get; set; }
    public ZoneView Zone { get; set; }
    public MapGoodsView Goods { get; set; }
    public MoonBridgeView MoonBridge { get; set; }
    public GroundDustView Dust { get; set; }
    public CrumbView Crumbs { get; set; }
    public CoinFieldView Coins { get; set; }
}
