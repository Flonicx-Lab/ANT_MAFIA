// 값을 받지 않고 놓을 장물을 정한다.
public class FreeLootDesk
{
    // 열었지만 자리가 없어 아직 못 놓은 첫 장물이다. 여는 순서대로 밀리므로 가장 앞의 것만 기억한다. 없으면 null이다.
    public LootKind? Owed { get; private set; }

    // 달을 열면 다른 장물은 더 놓지 않으므로 밀린 것을 버린다.
    internal void Owe(LootKind kind) => Owed = kind == LootKind.Moon ? kind : Owed ?? kind;

    // 달은 들려야 판이 끝나므로, 다 뜯겨 없어져도 다시 놓는다.
    internal void OweMissingMoon(LootKind unlockedLoot, LootTable table)
    {
        if (unlockedLoot == LootKind.Moon && table.Find(LootKind.Moon) == null)
        {
            Owe(LootKind.Moon);
        }
    }

    // 하나를 놓았다. 그 뒤에 연 것이 있으면 다음 차례로 넘긴다.
    internal void Settle(LootKind unlockedLoot) => Owed = Owed < unlockedLoot ? Owed + 1 : null;

    internal void Restore(LootKind? owed) => Owed = owed;
}
