using System.Collections.Generic;

// 서버에 남길 한 판의 진행 상태를 담는다.
public class ProgressSnapshot
{
    public Money Balance { get; }
    public Money Revenue { get; }
    public int HireCount { get; }
    public IReadOnlyList<Squad> Squads { get; }

    // 서버 기획표 Stages 순서의 단계 번호로 0부터 시작한다.
    public int StageIndex { get; }

    public ProgressSnapshot(
        Money balance,
        Money revenue,
        int hireCount,
        IReadOnlyList<Squad> squads,
        int stageIndex = 0)
    {
        StageIndex = stageIndex;
        Balance = balance;
        Revenue = revenue;
        HireCount = hireCount;
        Squads = squads;
    }
}
