using System;

// 구역마다 더 있는 물건을 어떻게 쓰는지 처음 하는 사람도 알아듣는 말로 만든다.
public static class SideLootGuide
{
    // 상점 줄에 늘 보이는 한 줄이다. 숫자는 풍선에만 적는다.
    public static string DescribeUse(LootKind kind, HeistTuning tuning)
    {
        return kind switch
        {
            LootKind.Cheese => "주변 이동 속도 증가",
            LootKind.Wine => "여럿이 통째로 들기",
            LootKind.Hive => "꿀 위에서 이동 속도 증가",
            LootKind.CashBag => "자물쇠 파괴로 큰돈 획득",
            _ => null
        };
    }

    public static string DescribeEffect(LootKind kind, LootSpec spec, HeistTuning tuning)
    {
        string total = $"${spec.Pieces * spec.PiecePrice:#,##0.##}";

        return kind switch
        {
            LootKind.Cheese => $"옆 장물로 갈 때\n이동 속도 {AntGuide.FormatRise(tuning.AromaSpeedRatio)}",
            LootKind.Wine => $"{CountLifters(kind, tuning)}마리가 함께 들 때\n{total} 획득",
            LootKind.Hive => $"꿀 위에서\n이동 속도 {AntGuide.FormatRise(tuning.HoneySpeedRatio)}",
            LootKind.CashBag => $"자물쇠 파괴\n{total} 획득",
            _ => null
        };
    }

    private static int CountLifters(LootKind kind, HeistTuning tuning)
    {
        return (int)Math.Ceiling(LiftYard.GetWholeStrength(kind) / tuning.LiftStrength);
    }
}
