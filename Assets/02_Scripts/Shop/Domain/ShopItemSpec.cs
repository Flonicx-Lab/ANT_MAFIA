// 암시장 물건 하나의 값이다. 가격표에 적힌 순서가 같은 종류 안의 진열 순서다.
public class ShopItemSpec
{
    public ShopItem Item { get; set; }
    public ShopCategory Category { get; set; }
    public decimal FirstCost { get; set; }
    public decimal CostGrowth { get; set; } = 1m;
    public int MaxCount { get; set; } = 1;

    // 팔기 시작하는 구역이다.
    public int StageIndex { get; set; }
}
