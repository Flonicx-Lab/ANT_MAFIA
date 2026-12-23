using System;
using System.Collections.Generic;

// 구역에 놓인 장물 목록과 차지한 칸을 관리한다.
public class LootTable
{
    private readonly IReadOnlyList<LootSpec> _specs;
    private readonly List<Loot> _loots = new();

    // 다 뜯기거나 통째로 옮겨져 없어질 때마다 부른다.
    public event Action<LootKind> Emptied;

    public IReadOnlyList<Loot> Loots => _loots;
    public TreasureDraw Treasures { get; }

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

    public LootTable(IReadOnlyList<LootSpec> specs, Random random)
    {
        _specs = specs;
        Treasures = new TreasureDraw(random);
    }

    public void Place(LootKind kind, bool isGolden = false)
    {
        Add(new HeistLootSnapshot
        {
            Kind = kind,
            RemainingPieces = _specs[(int)kind].Pieces,
            IsGolden = isGolden,
            IsTreasure = Treasures.Draw(kind, _loots.Exists(loot => loot.Kind == kind && loot.IsTreasure))
        });
    }

    public void Restore(HeistSnapshot game)
    {
        Treasures.Restore(game.PlacedCounts);
        _loots.Clear();

        // 자리 번호는 저장하지 않으므로 저장 순서대로 앞 번호부터 놓는다.
        foreach (HeistLootSnapshot snapshot in game.Loots)
        {
            Add(snapshot);
        }
    }

    public Loot Find(LootKind kind) => _loots.Find(loot => loot.Kind == kind);

    // 그 유형의 개미가 고를 장물이다. 다리가 닿기 전의 달에는 다리를 놓을 걷는 개미만 간다. 붙을 자리가 남았는지는 부르는 쪽이 답한다. 없으면 null이다.
    public Loot FindBiteTarget(ColonyAntKind antKind, Predicate<Loot> hasRoom)
    {
        Loot target = null;

        foreach (Loot loot in _loots)
        {
            bool isCandidate = !loot.IsBeingLifted && !loot.IsKept && loot.RemainingPieces > 0
                && !SideLoot.IsWholeOnly(loot.Kind) && (loot.IsReachable || antKind != ColonyAntKind.Winged)
                && hasRoom(loot);

            if (isCandidate && (target == null || IsPreferred(antKind, loot, target)))
            {
                target = loot;
            }
        }

        return target;
    }

    // 지금 개미가 붙어 뜯을 수 있는 자리의 수다. 이미 붙은 자리도 센다.
    public int CountBiteSpots()
    {
        int spots = 0;

        foreach (Loot loot in _loots)
        {
            bool canBite = !loot.IsBeingLifted && !loot.IsKept && !SideLoot.IsWholeOnly(loot.Kind);
            spots += canBite ? _specs[(int)loot.Kind].BiteSpots : 0;
        }

        return spots;
    }

    public void RemoveEmpty()
    {
        for (int i = _loots.Count - 1; i >= 0; i--)
        {
            if (_loots[i].RemainingPieces == 0)
            {
                LootKind kind = _loots[i].Kind;
                _loots.RemoveAt(i);
                Emptied?.Invoke(kind);
            }
        }
    }

    private void Add(HeistLootSnapshot snapshot) => _loots.Add(new Loot(snapshot, FindFreeSpotIndex()));

    // 일개미는 가까운 장물을, 장수개미는 많이 남은 장물을, 날개개미는 뒤 구역의 종류 가운데 먼 장물을 먼저 고른다.
    private static bool IsPreferred(ColonyAntKind antKind, Loot loot, Loot other)
    {
        if (antKind == ColonyAntKind.Winged)
        {
            LootKind home = SideLoot.GetHome(loot.Kind);
            LootKind otherHome = SideLoot.GetHome(other.Kind);

            return home == otherHome ? loot.SpotIndex > other.SpotIndex : home > otherHome;
        }

        if (antKind == ColonyAntKind.Soldier && loot.RemainingPieces != other.RemainingPieces)
        {
            return loot.RemainingPieces > other.RemainingPieces;
        }

        return loot.SpotIndex < other.SpotIndex;
    }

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
