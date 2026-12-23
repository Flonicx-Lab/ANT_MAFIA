// 개미 유형과 직원, 진화 재주를 처음 하는 사람도 알아듣는 말로 만든다. 상점과 놀이판이 함께 쓴다.
public static class AntGuide
{
    public const string CapoName = "간부";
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
            HeistPurchase.Worker => "장물을 뜯어 구멍으로 나른다",
            HeistPurchase.Collector => "바닥에 떨어진 돈을 대신 줍는다",
            HeistPurchase.Soldier => $"느리게 뜯지만 {tuning.SoldierBiteAmount}배를 물어 온다",
            HeistPurchase.HoneyPot => "구멍 옆에서 조각을 받아 한꺼번에 넣는다",
            HeistPurchase.Winged => "날아서 빠르게 오간다",
            HeistPurchase.Errand => "빈자리에 고른 장물을 놓는다",
            HeistPurchase.Boss => $"함께 들 때 모두의 힘이 {CrewStats.BossLiftRatio:0.##}배가 된다",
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
        return $"모자를 쓰고 일개미 {tuning.CapoWorkRatio}마리 몫을 나른다\n"
            + $"함께 뜯는 개미가 {tuning.CapoNearBiteRatio:0.##}배 빨라진다";
    }

    // 무엇이 답답할 때 사면 좋은지다.
    public static string DescribeRemedy(HeistPurchase type)
    {
        return type switch
        {
            HeistPurchase.Worker => "많을수록 돈이 빨리 모인다",
            HeistPurchase.Collector => "바닥에 돈이 쌓이면 산다",
            HeistPurchase.Soldier => "조각 뜯기가 느리면 산다",
            HeistPurchase.HoneyPot => "구멍 앞 줄이 길면 산다",
            HeistPurchase.Winged => "오가는 길이 멀면 산다",
            _ => null
        };
    }

    // 진화하지 않았으면 null이다.
    public static string DescribeSkill(AntEvolution evolution, HeistTuning tuning)
    {
        return evolution switch
        {
            AntEvolution.Sugar => $"설탕 개미: {tuning.SugarWalkSpeedRatio:0.##}배 빨리 걷는다",
            AntEvolution.Sticky => $"끈끈이 개미: {tuning.StickyBiteAmount}조각을 더 붙여 온다",
            AntEvolution.Merchant => $"장사 개미: 함께 들 때 {tuning.MerchantLiftRatio:0.##}마리 몫을 한다",
            AntEvolution.IronJaw =>
                $"강철턱 개미: 뜯는 시간이 {(1d - tuning.IronJawBiteTimeRatio) * PercentScale:0}% 짧다",
            _ => null
        };
    }
}
