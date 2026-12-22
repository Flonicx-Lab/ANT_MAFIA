using System.Collections.Generic;

// 저장할 개미 한 마리의 유형, 진화, 장물별 나른 횟수다.
public class HeistAntSnapshot
{
    public ColonyAntKind Kind { get; set; }
    public AntEvolution Evolution { get; set; }

    // LootKind 순서이며 지구는 없다.
    public IReadOnlyList<int> CarryCounts { get; set; }
}
