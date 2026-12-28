using System;

// 치즈 냄새와 벌집에서 흐른 꿀이 어느 장물까지 닿는지 답한다.
public class LootAura
{
    private readonly LootTable _table;
    private readonly HeistTuning _tuning;
    private Loot _hive;
    private double _honeySeconds;

    // 꿀을 흘린 벌집이다. 벌집이 없어져도 마르기 전에는 남는다. 없으면 null이다.
    public Loot HoneySource => _honeySeconds > 0d ? _hive : null;

    // 0이면 다 말랐고, 막 흐른 꿀은 1이다.
    public double HoneyRatio => _honeySeconds / _tuning.HoneySeconds;

    public LootAura(LootTable table, HeistTuning tuning)
    {
        _table = table;
        _tuning = tuning;
    }

    internal void Advance(double seconds) => _honeySeconds = Math.Max(0d, _honeySeconds - seconds);

    internal void Spill(Loot hive)
    {
        _hive = hive;
        _honeySeconds = _tuning.HoneySeconds;
    }

    public bool IsHoneyed(Loot loot) => _honeySeconds > 0d && loot.IsNear(_hive, _tuning.HoneyRadius);

    public bool IsSmelled(Loot loot)
    {
        Loot cheese = _table.Find(LootKind.Cheese);

        return cheese != null && !cheese.IsBeingLifted && cheese.RemainingPieces > 0
            && loot.IsNear(cheese, _tuning.AromaRadius);
    }
}
