using System.Collections.Generic;

// 저장할 개미 한 마리의 유형, 진화, 계급, 조, 장물별 나른 횟수다.
public class HeistAntSnapshot
{
    public ColonyAntKind Kind { get; set; }
    public AntEvolution Evolution { get; set; }
    public bool IsCapo { get; set; }

    // 간부와 조원이 함께 쓰는 조 번호다. 조가 없으면 0이다.
    public int SquadNumber { get; set; }

    // LootKind 순서이며 달은 없다.
    public IReadOnlyList<int> CarryCounts { get; set; }
}
