// 개미, 강화, 직원 하나의 첫 값과 오르는 배수, 최대 구매 수, 팔기 시작하는 구역이다.
public class PurchaseSpec
{
    public decimal FirstCost { get; set; }
    public decimal CostGrowth { get; set; } = 1m;
    public int MaxCount { get; set; }
    public int StageIndex { get; set; }
}
