// 강화나 물건을 사기 전후의 값을 불편과 같은 말로 한 줄에 적는다. 상점과 맵의 값표가 함께 쓴다.
public static class EffectGuide
{
    private const double PercentScale = 100d;

    // isMax면 산 뒤 값이 없어 지금 값만 적는다.
    public static string Describe(HeistPurchase purchase, EffectMeter meter, bool isMax)
    {
        (double now, double next) = meter.Compare(purchase);
        double? after = isMax ? null : next;

        return purchase switch
        {
            HeistPurchase.Jaw => Format($"{LootShopRow.FindName(meter.Loot)} 뜯기", now, after, "초"),
            HeistPurchase.Crit => Format("급소", now * PercentScale, after * PercentScale, "%"),
            HeistPurchase.Mouth => Format("한 입", now, after, "조각"),
            HeistPurchase.HoleWidth or HeistPurchase.HoneyPot => Format("구멍 1초에", now, after, "마리"),
            HeistPurchase.Walk => Format("왕복", now, after, "초"),
            HeistPurchase.Collector => Format("1초에 줍기", now, after, "달러"),
            HeistPurchase.Errand when now <= 0d => Format("하나 놓고 쉬기", next, null, "초"),
            HeistPurchase.Errand => Format("쉬기", now, after, "초"),
            HeistPurchase.Boss => Format("드는 힘", now, after, string.Empty),
            _ => Format(string.Empty, now, after, "마리")
        };
    }

    // 숫자 하나로 견줄 수 없는 물건은 null이다.
    public static string Describe(ShopItem item, EffectMeter meter, HeistTuning tuning)
    {
        (double now, double next) = meter.Compare(item);
        double bargainPercent = (double)tuning.BargainRatePerCount * PercentScale;

        return item switch
        {
            ShopItem.LeatherBag or ShopItem.SteelTeeth => Format("한 입", now, next, "조각"),
            ShopItem.WheelShoes => Format("빈 입 이동", now, next, "초"),
            ShopItem.HoneyRoad => Format("왕복", now, next, "초"),
            ShopItem.SecondHole => Format("구멍 1초에", now, next, "마리"),
            ShopItem.Slide => Format("먼 장물 이동", now * PercentScale, next * PercentScale, "%"),
            ShopItem.Bargain => Format("조각 값 웃돈", now * bargainPercent, next * bargainPercent, "%"),
            _ => null
        };
    }

    private static string Format(string label, double now, double? next, string unit)
    {
        string head = label.Length == 0 ? string.Empty : $"{label} ";
        string tail = next.HasValue ? $" → {Round(next.Value)}" : string.Empty;

        return $"{head}{Round(now)}{tail}{unit}";
    }

    // 줄이 짧아 소수는 한 자리만 적고, 1보다 작은 값만 차이가 보이게 두 자리를 적는다.
    private static string Round(double value) => value.ToString(value < 1d ? "0.##" : "#,##0.#");
}
