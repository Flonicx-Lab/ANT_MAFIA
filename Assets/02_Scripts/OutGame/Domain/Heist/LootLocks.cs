using System.Collections.Generic;

// 돈을 내고 연 장물을 기억하고, 다음 것을 열 수 있는지 답한다.
public class LootLocks
{
    private readonly HashSet<LootKind> _openedSides = new();

    // 원래 장물은 순서대로 열려 가장 뒤의 것만 기억한다.
    public LootKind Unlocked { get; private set; }
    public IReadOnlyCollection<LootKind> OpenedSides => _openedSides;

    // 이 물건들이 생기기 전에 저장한 기록은 null이다.
    public void Restore(LootKind unlocked, IReadOnlyList<LootKind> openedSides)
    {
        Unlocked = unlocked;
        _openedSides.Clear();

        if (openedSides != null)
        {
            _openedSides.UnionWith(openedSides);
        }
    }

    public bool IsOpen(LootKind kind) => SideLoot.IsSide(kind) ? _openedSides.Contains(kind) : kind <= Unlocked;

    public HeistFailure CheckNext(int stageIndex)
    {
        if (Unlocked == LootKind.Moon)
        {
            return HeistFailure.MaxReached;
        }

        return (int)Unlocked >= stageIndex ? HeistFailure.NotUnlocked : HeistFailure.None;
    }

    public HeistFailure CheckSide(LootKind kind)
    {
        if (IsOpen(kind))
        {
            return HeistFailure.MaxReached;
        }

        if (Unlocked == LootKind.Moon)
        {
            return HeistFailure.PlacingClosed;
        }

        return SideLoot.GetHome(kind) > Unlocked ? HeistFailure.NotUnlocked : HeistFailure.None;
    }

    public void OpenNext() => Unlocked++;

    public void OpenSide(LootKind kind) => _openedSides.Add(kind);

    // 놓을 수 있는 것을 구역 순서로 늘어놓는다. 달은 저절로 놓이므로 넣지 않는다.
    public List<LootKind> ListPlaceable()
    {
        List<LootKind> kinds = new();

        for (int i = 0; i < SideLoot.Kinds.Count; i++)
        {
            LootKind home = SideLoot.GetHome(SideLoot.Kinds[i]);

            if (IsOpen(home))
            {
                kinds.Add(home);
            }

            if (IsOpen(SideLoot.Kinds[i]))
            {
                kinds.Add(SideLoot.Kinds[i]);
            }
        }

        return kinds;
    }
}
