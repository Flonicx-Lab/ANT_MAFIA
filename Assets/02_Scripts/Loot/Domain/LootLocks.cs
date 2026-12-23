using System.Collections.Generic;

// 돈을 내고 연 장물을 기억하고, 다음 것을 열 수 있는지 답한다.
public class LootLocks
{
    private readonly HashSet<LootKind> _openedSides = new();

    // 원래 장물은 순서대로 열려 가장 뒤의 것만 기억한다.
    public LootKind Unlocked { get; private set; }
    public IReadOnlyCollection<LootKind> OpenedSides => _openedSides;

    // 이 물건들이 생기기 전에 저장한 기록은 null이다.
    internal void Restore(LootKind unlocked, IReadOnlyList<LootKind> openedSides)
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

    internal void OpenNext() => Unlocked++;

    internal void OpenSide(LootKind kind) => _openedSides.Add(kind);

    // 심부름꾼에게 맡길 수 있는 원래 장물이다. 특수한 물건은 하나만 놓이고 달은 저절로 놓이므로 넣지 않는다.
    public List<LootKind> ListErrandLoots()
    {
        List<LootKind> kinds = new();

        for (LootKind kind = LootKind.Sugar; kind < LootKind.Moon; kind++)
        {
            if (IsOpen(kind))
            {
                kinds.Add(kind);
            }
        }

        return kinds;
    }
}
