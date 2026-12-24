// 강화나 물건이 바꾸는 수치를 상점의 설명 풍선에 정수로 적는다. 시간과 속도는 달라지는 비율로 적는다.
public static class EffectGuide
{
    private const double PercentScale = 100d;

    // isMax면 산 뒤 값이 없어 지금 값만 적는다. 견줄 것이 없으면 null이다.
    public static string Describe(HeistPurchase purchase, EffectMeter meter, bool isMax)
    {
        (double now, double next) = meter.Compare(purchase);
        double? after = isMax ? null : next;

        return purchase switch
        {
            HeistPurchase.Jaw => DescribeRate("깨무는 시간", now, after),
            HeistPurchase.Crit => $"급소 확률\n{FormatChange(now * PercentScale, after * PercentScale, "{0:0}%")}",
            HeistPurchase.Mouth or HeistPurchase.SoldierTraining or HeistPurchase.WingedTraining =>
                $"깨무는 양\n{FormatChange(now, after, "{0:0}조각")}",
            HeistPurchase.Walk => DescribeRate("왕복 시간", now, after),
            HeistPurchase.Collector or HeistPurchase.CollectorTraining =>
                $"초당 줍는 돈\n{FormatChange(now, after, "${0:#,##0}")}",
            HeistPurchase.HoneyPotTraining => DescribeRate("입장 속도", now, after),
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
            ShopItem.LeatherBag => $"운반량\n{FormatChange(now, next, "{0:0}배")}",
            ShopItem.SteelTeeth => DescribeRate("함께 깨무는 속도", now, next),
            ShopItem.WheelShoes => DescribeRate("빈손 이동 시간", now, next),
            ShopItem.HoneyRoad => DescribeRate("함께 걷는 속도", now, next),
            ShopItem.SecondHole => DescribeRate("먼 장물 운반 거리", now, next),
            ShopItem.Slide => DescribeRate("통째로 운반 시간", now, next),
            ShopItem.Bargain => $"조각 판매가 +{bargainPercent:0}%",
            _ => null
        };
    }

    // 시간과 속도는 정수로 줄이면 산 뒤에도 같은 값으로 보여 비율로 적는다.
    private static string DescribeRate(string label, double now, double? next)
    {
        return next.HasValue ? $"{label}\n{AntGuide.FormatRise(next.Value / now)}" : null;
    }

    private static string FormatChange(double now, double? next, string format)
    {
        string shownNow = string.Format(format, now);

        return next.HasValue ? $"{shownNow} → {string.Format(format, next.Value)}" : shownNow;
    }
}
