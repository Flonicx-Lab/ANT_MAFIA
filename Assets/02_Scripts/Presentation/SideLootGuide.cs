using System;

// 구역마다 더 있는 물건을 어떻게 쓰는지 처음 하는 사람도 알아듣는 말로 만든다.
public static class SideLootGuide
{
    // 상점 줄에 늘 보이는 한 줄이다.
    public static string DescribeUse(LootKind kind, HeistTuning tuning)
    {
        return kind switch
        {
            LootKind.Cheese => "냄새가 퍼진다",
            LootKind.Wine => $"{CountLifters(kind, tuning)}마리가 함께 든다",
            LootKind.Hive => "꿀이 흐른다",
            LootKind.CashBag => "자물쇠를 부순다",
            _ => null
        };
    }

    public static string DescribeEffect(LootKind kind, LootSpec spec, HeistTuning tuning)
    {
        string total = $"${spec.Pieces * spec.PiecePrice:#,##0.##}";

        return kind switch
        {
            LootKind.Cheese => $"곁의 장물로 가는 개미가 {tuning.AromaSpeedRatio:0.##}배 빨라진다",
            LootKind.Wine => $"깨물 수 없다. 일개미 {CountLifters(kind, tuning)}마리 힘이 모이면 통째로 들어 {total}를 번다",
            LootKind.Hive => $"꿀을 밟은 개미는 {tuning.HoneySpeedRatio:0.##}배 빨라진다",
            LootKind.CashBag => $"다 부수면 {total}가 한꺼번에 쏟아진다",
            _ => null
        };
    }

    private static int CountLifters(LootKind kind, HeistTuning tuning)
    {
        return (int)Math.Ceiling(LiftYard.GetWholeStrength(kind) / tuning.LiftStrength);
    }
}
