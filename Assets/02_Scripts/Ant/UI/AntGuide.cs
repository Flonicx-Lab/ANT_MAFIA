// 개미 유형과 직원, 진화 재주를 처음 하는 사람도 알아듣는 말로 만든다. 상점과 놀이판이 함께 쓴다.
public static class AntGuide
{
    public const string CapoName = "간부";
    public const string MemberName = "조원";
    private const double PercentScale = 100d;

    // 개미가 아닌 상점 항목은 null이다.
    public static string FindName(HeistPurchase type)
    {
        return type switch
        {
            HeistPurchase.Worker => "일개미",
            HeistPurchase.Collector => "수금개미",
            HeistPurchase.Soldier => "장수개미",
            HeistPurchase.HoneyPot => "꿀단지개미",
            HeistPurchase.Winged => "날개개미",
            HeistPurchase.Errand => "심부름꾼",
            HeistPurchase.Boss => "부두목",
            _ => null
        };
    }

    public static string DescribeJob(HeistPurchase type, HeistTuning tuning)
    {
        return type switch
        {
            HeistPurchase.Worker => "장물을 깨물어 운반",
            HeistPurchase.Collector => "떨어진 돈 줍기",
            HeistPurchase.Soldier => "한 번에 크게 깨물기",
            HeistPurchase.HoneyPot => "조각 모아 한 번에 넣기",
            HeistPurchase.Winged => "날아서 빠르게 운반",
            HeistPurchase.Errand => "빈자리에 장물 자동 배치",
            HeistPurchase.Boss => $"통째로 드는 힘 {FormatRise(CrewStats.BossLiftRatio)}",
            _ => null
        };
    }

    public static HeistPurchase FindType(ColonyAntKind kind)
    {
        return kind switch
        {
            ColonyAntKind.Soldier => HeistPurchase.Soldier,
            ColonyAntKind.Winged => HeistPurchase.Winged,
            _ => HeistPurchase.Worker
        };
    }

    public static string FindName(ColonyAntKind kind) => FindName(FindType(kind));

    public static string DescribeCapo(HeistTuning tuning)
    {
        return $"조원 {tuning.CapoMergeCount - 1}마리 속도 {FormatRise(tuning.CapoCrewPaceRatio)}";
    }

    public static string DescribeMember(HeistTuning tuning) => $"속도 {FormatRise(tuning.CapoCrewPaceRatio)}";

    // 하는 일만으로는 사는 까닭이 안 보이는 것만 적는다. 나머지는 null이다.
    public static string DescribeBenefit(HeistPurchase type, HeistTuning tuning)
    {
        return type switch
        {
            HeistPurchase.Worker => "수익 증가",
            HeistPurchase.HoneyPot => $"짐 맡긴 개미 속도 {FormatRise(tuning.HoneyMealSpeedRatio)}",
            HeistPurchase.Soldier => $"깨무는 양 {tuning.SoldierBiteAmount}배",
            _ => null
        };
    }

    // 진화하지 않았으면 null이다.
    public static string FindName(AntEvolution evolution)
    {
        return evolution switch
        {
            AntEvolution.Sugar => "설탕 개미",
            AntEvolution.Sticky => "끈끈이 개미",
            AntEvolution.Merchant => "장사 개미",
            AntEvolution.IronJaw => "강철턱 개미",
            _ => null
        };
    }

    // 진화하지 않았으면 null이다.
    public static string DescribeSkill(AntEvolution evolution, HeistTuning tuning)
    {
        return evolution switch
        {
            AntEvolution.Sugar => $"이동 속도 {FormatRise(tuning.SugarWalkSpeedRatio)}",
            AntEvolution.Sticky => $"운반량 +{tuning.StickyBiteAmount}",
            AntEvolution.Merchant => $"통째로 드는 힘 {tuning.MerchantLiftRatio:0.##}배",
            AntEvolution.IronJaw => $"깨무는 속도 {1d / tuning.IronJawBiteTimeRatio:0.##}배",
            _ => null
        };
    }

    // 1.3배를 「+30%」로, 0.7배를 「-30%」로 적는다.
    public static string FormatRise(double ratio) => $"{(ratio - 1d) * PercentScale:+0;-0;0}%";
}
