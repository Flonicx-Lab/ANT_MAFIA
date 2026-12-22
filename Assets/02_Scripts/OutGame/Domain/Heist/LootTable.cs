using System.Collections.Generic;

// 구역에 놓인 장물 목록과 차지한 칸을 관리한다.
public class LootTable
{
    private readonly IReadOnlyList<LootSpec> _specs;
    private readonly List<Loot> _loots = new();

    public IReadOnlyList<Loot> Loots => _loots;

    public int UsedCells
    {
        get
        {
            int cells = 0;

            foreach (Loot loot in _loots)
            {
                cells += _specs[(int)loot.Kind].Cells;
            }

            return cells;
        }
    }

    public LootTable(IReadOnlyList<LootSpec> specs)
    {
        _specs = specs;
    }

    public void Place(LootKind kind) => _loots.Add(new Loot(kind, FindFreeSpotIndex(), _specs[(int)kind].Pieces));

    public void Restore(IReadOnlyList<HeistLootSnapshot> snapshots)
    {
        _loots.Clear();

        foreach (HeistLootSnapshot snapshot in snapshots)
        {
            Loot loot = new(snapshot.Kind, FindFreeSpotIndex(), snapshot.RemainingPieces);

            if (snapshot.IsMarked)
            {
                loot.ToggleMark();
            }

            _loots.Add(loot);
        }
    }

    public Loot Find(LootKind kind) => _loots.Find(loot => loot.Kind == kind);

    // 빈자리가 있는 장물 중 가장 뒤쪽 장물이다. 없으면 null이다.
    public Loot FindBiteTarget()
    {
        Loot target = null;

        foreach (Loot loot in _loots)
        {
            bool hasSpot = !loot.IsBeingLifted && loot.RemainingPieces > 0
                && loot.BiterCount < _specs[(int)loot.Kind].BiteSpots;

            if (hasSpot && (target == null || loot.Kind > target.Kind))
            {
                target = loot;
            }
        }

        return target;
    }

    public void RemoveEmpty() => _loots.RemoveAll(loot => loot.RemainingPieces == 0);

    private int FindFreeSpotIndex()
    {
        int index = 0;

        while (_loots.Exists(loot => loot.SpotIndex == index))
        {
            index++;
        }

        return index;
    }
}
