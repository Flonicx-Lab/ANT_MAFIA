// 개미, 강화, 직원 하나의 첫 값과 오르는 배수, 최대 구매 수, 팔기 시작하는 구역과 구역마다 풀리는 수다.
public class PurchaseSpec
{
    public decimal FirstCost { get; set; }
    public decimal CostGrowth { get; set; } = 1m;
    public int MaxCount { get; set; }
    public int StageIndex { get; set; }

    // 팔기 시작하는 구역부터 구역마다 이만큼씩 더 살 수 있다.
    public int CountPerStage { get; set; }
}
