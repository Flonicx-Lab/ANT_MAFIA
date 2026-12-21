using System.Collections.Generic;

// 서버에 남길 한 판의 진행 상태를 담는다.
public class ProgressSnapshot
{
    public Money Balance { get; }
    public Money Revenue { get; }
    public int HireCount { get; }
    public IReadOnlyList<Squad> Squads { get; }

    public ProgressSnapshot(Money balance, Money revenue, int hireCount, IReadOnlyList<Squad> squads)
    {
        Balance = balance;
        Revenue = revenue;
        HireCount = hireCount;
        Squads = squads;
    }
}
