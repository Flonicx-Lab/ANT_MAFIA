using System;
using System.Collections.Generic;

// 끝난 판의 기록에서 결산 신문에 실을 것을 고른다.
public class RunNews
{
    // 결산에 늘어선 군단의 수와 같다.
    public int AntCount { get; }

    // 산 순서다.
    public IReadOnlyList<Henchman> Accomplices { get; }

    // 동네 소식이 될, 한 번이라도 통째로 훔친 장물이다. 달은 큰 기사로 나가므로 뺀다.
    public IReadOnlyList<LootKind> StolenKinds { get; }

    public bool IsWholeGang => Accomplices.Count == Enum.GetValues(typeof(Henchman)).Length;

    public RunNews(HeistManager heist)
    {
        AntCount = heist.Ant.Ants.Count;
        Accomplices = heist.Shop.Henchmen.Hired;
        List<LootKind> stolenKinds = new();

        foreach (LootKind kind in Enum.GetValues(typeof(LootKind)))
        {
            if (kind != LootKind.Moon && heist.Lift.HasLifted(kind))
            {
                stolenKinds.Add(kind);
            }
        }

        StolenKinds = stolenKinds;
    }
}
