using System;

// 구역마다 더 있는 물건을 어떻게 쓰는지 처음 하는 사람도 알아듣는 말로 만든다.
public static class SideLootGuide
{
    // 상점 줄에 늘 보이는 한 줄이다.
    public static string DescribeUse(LootKind kind, HeistTuning tuning)
    {
        return kind switch
        {
            LootKind.Cheese => "냄새로 이동 가속",
            LootKind.Wine => $"{CountLifters(kind, tuning)}마리 필요",
            LootKind.Hive => "꿀로 이동 가속",
            LootKind.CashBag => "자물쇠 부수기",
            _ => null
        };
    }

    public static string DescribeEffect(LootKind kind, LootSpec spec, HeistTuning tuning)
    {
        string total = $"${spec.Pieces * spec.PiecePrice:#,##0.##}";

        return kind switch
        {
            LootKind.Cheese => $"곁의 장물로 갈 때 이동 속도 {AntGuide.FormatRise(tuning.AromaSpeedRatio)}",
            LootKind.Wine => $"뜯기 불가, 일개미 {CountLifters(kind, tuning)}마리 힘으로 통째로 들면 {total}",
            LootKind.Hive => $"꿀을 밟은 개미의 이동 속도 {AntGuide.FormatRise(tuning.HoneySpeedRatio)}",
            LootKind.CashBag => $"다 부수면 한꺼번에 {total}",
            _ => null
        };
    }

    private static int CountLifters(LootKind kind, HeistTuning tuning)
    {
        return (int)Math.Ceiling(LiftYard.GetWholeStrength(kind) / tuning.LiftStrength);
    }
}
