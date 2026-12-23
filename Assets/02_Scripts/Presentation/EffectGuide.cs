// 강화나 물건이 바꾸는 수치를 지금 값과 산 뒤 값으로 적는다. 상점의 설명 풍선만 쓰고, 줄과 값표에는 무엇이 좋아지는지만 적는다.
public static class EffectGuide
{
    private const double PercentScale = 100d;

    // isMax면 산 뒤 값이 없어 지금 값만 적는다. 숫자로 견줄 것이 없으면 null이다.
    public static string Describe(HeistPurchase purchase, EffectMeter meter, bool isMax)
    {
        (double now, double next) = meter.Compare(purchase);
        double? after = isMax ? null : next;

        return purchase switch
        {
            // 한 자리로는 산 뒤에도 같은 값으로 보일 수 있다.
            HeistPurchase.Jaw => $"깨무는 시간\n{FormatChange(now, after, "{0:0.##}초")}",
            HeistPurchase.Crit => $"급소 확률\n{FormatChange(now * PercentScale, after * PercentScale, "{0:0.#}%")}",
            HeistPurchase.Mouth or HeistPurchase.SoldierTraining or HeistPurchase.WingedTraining =>
                $"깨무는 양\n{FormatChange(now, after, "{0:0.#}조각")}",
            HeistPurchase.Walk => $"왕복 시간\n{FormatChange(now, after, "{0:0.#}초")}",
            HeistPurchase.Collector or HeistPurchase.CollectorTraining =>
                $"초당 줍는 돈\n{FormatChange(now, after, "${0:#,##0.#}")}",
            HeistPurchase.HoneyPotTraining => $"초당 입장\n{FormatChange(now, after, "{0:0.#}마리")}",
            _ => null
        };
    }

    // 숫자로 견줄 것이 없는 물건은 null이다.
    public static string Describe(ShopItem item, EffectMeter meter, HeistTuning tuning)
    {
        (double now, double next) = meter.Compare(item);
        double bargainPercent = next * (double)tuning.BargainRatePerCount * PercentScale;

        return item switch
        {
            ShopItem.LeatherBag => $"운반량\n{FormatChange(now, next, "{0:0.#}배")}",
            ShopItem.SteelTeeth => $"함께 깨무는 속도\n{FormatChange(now, next, "{0:0.#}배")}",
            ShopItem.WheelShoes => $"빈손 이동 시간\n{FormatChange(now, next, "{0:0.##}초")}",
            ShopItem.HoneyRoad => $"함께 걷는 속도\n{FormatChange(now, next, "{0:0.#}배")}",
            ShopItem.SecondHole => $"먼 장물 운반 거리\n{FormatChange(now * PercentScale, next * PercentScale, "{0:0.#}%")}",
            ShopItem.Slide => $"통째로 운반 시간\n{FormatChange(now, next, "{0:0.#}초")}",
            ShopItem.Bargain => $"조각 판매가 +{bargainPercent:0.#}%",
            _ => null
        };
    }

    private static string FormatChange(double now, double? next, string format)
    {
        string shownNow = string.Format(format, now);

        return next.HasValue ? $"{shownNow} → {string.Format(format, next.Value)}" : shownNow;
    }
}
