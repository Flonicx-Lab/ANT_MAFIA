// 강화나 물건을 산 뒤의 값 하나를 적는다. 상점의 설명 풍선만 쓰고, 줄과 값표에는 무엇이 좋아지는지만 적는다.
public static class EffectGuide
{
    private const double PercentScale = 100d;

    // isMax면 산 뒤 값이 없어 지금 값을 적는다. 숫자로 견줄 것이 없으면 null이다.
    public static string Describe(HeistPurchase purchase, EffectMeter meter, bool isMax)
    {
        (double now, double next) = meter.Compare(purchase);
        string head = isMax ? "지금" : "사면";
        double shown = isMax ? now : next;

        return purchase switch
        {
            HeistPurchase.Jaw => $"{head} 뜯기 {Round(shown)}초",
            HeistPurchase.Crit => $"{head} 급소 {Round(shown * PercentScale)}%",
            HeistPurchase.Mouth => $"{head} 한 입 {Round(shown)}조각",
            HeistPurchase.Walk => $"{head} 왕복 {Round(shown)}초",
            HeistPurchase.Collector or HeistPurchase.CollectorTraining => $"{head} 1초에 ${Round(shown)}",
            HeistPurchase.SoldierTraining or HeistPurchase.WingedTraining => $"{head} 한 입 {Round(shown)}조각",
            HeistPurchase.HoneyPotTraining => $"{head} 1초에 {Round(shown)}마리",
            _ => null
        };
    }

    // 숫자로 견줄 것이 없는 물건은 null이다.
    public static string Describe(ShopItem item, EffectMeter meter, HeistTuning tuning)
    {
        double next = meter.Compare(item).Next;

        return item switch
        {
            ShopItem.SteelTeeth => $"사면 다 함께 뜯을 때 {Round(next)}배",
            ShopItem.WheelShoes => $"사면 빈손 이동 {Round(next)}초",
            ShopItem.HoneyRoad => $"사면 다 함께 걸을 때 {Round(next)}배",
            ShopItem.Slide => $"사면 통째로 {Round(next)}초",
            ShopItem.Bargain => $"사면 웃돈 {Round(next * (double)tuning.BargainRatePerCount * PercentScale)}%",
            _ => null
        };
    }

    // 소수는 한 자리만 적고, 1보다 작은 값만 차이가 보이게 두 자리를 적는다.
    private static string Round(double value) => value.ToString(value < 1d ? "0.##" : "#,##0.#");
}
