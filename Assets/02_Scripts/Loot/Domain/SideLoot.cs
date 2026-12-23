using System.Collections.Generic;

// 구역의 원래 장물이 아닌 특수한 물건의 종류와, 저마다 어느 구역의 물건인지를 정한다.
public static class SideLoot
{
    public static IReadOnlyList<LootKind> Kinds { get; } = new[]
    {
        LootKind.Cheese, LootKind.Wine, LootKind.Hive, LootKind.CashBag
    };

    public static bool IsSide(LootKind kind) => kind > LootKind.Moon;

    // 같은 구역의 원래 장물이다. 원래 장물은 저 자신이다.
    public static LootKind GetHome(LootKind kind) => IsSide(kind) ? kind - LootKind.Cheese + LootKind.Sugar : kind;

    // 깨물 수 없어 통째로만 든다.
    public static bool IsWholeOnly(LootKind kind) => kind == LootKind.Wine;

    // 남은 조각이 자물쇠라 떼어도 돈이 되지 않고, 다 부수면 한꺼번에 돈이 된다.
    public static bool IsLocked(LootKind kind) => kind == LootKind.CashBag;

    // 카드가 조각을 떼면 쓰는 방법을 건너뛰게 된다.
    public static bool IsSealed(LootKind kind) => IsWholeOnly(kind) || IsLocked(kind);
}
