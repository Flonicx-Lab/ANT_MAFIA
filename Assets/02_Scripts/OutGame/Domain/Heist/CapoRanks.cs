using System.Linq;

// 일개미 여러 마리를 간부 한 마리로 합치고, 간부 수를 정해진 만큼으로 막는다.
public class CapoRanks
{
    private readonly HeistTuning _tuning;
    private readonly AntCrew _crew;
    private readonly HeistPurse _purse;

    public int Count => _crew.Ants.Count(ant => ant.IsCapo);
    public int Limit => _tuning.CapoLimit;

    // 합치려면 더 있어야 하는 일개미 수다.
    public int MissingCount
    {
        get
        {
            int missing = _tuning.CapoMergeCount - _crew.CountExpendable();

            return missing > 0 ? missing : 0;
        }
    }

    public CapoRanks(HeistTuning tuning, AntCrew crew, HeistPurse purse)
    {
        _tuning = tuning;
        _crew = crew;
        _purse = purse;
    }

    // 한 마리가 간부가 되고 나머지는 사라진다. 사라진 개미가 물고 있던 짐의 값은 바닥 돈이 된다.
    public HeistFailure Merge()
    {
        if (Count >= Limit)
        {
            return HeistFailure.MaxReached;
        }

        if (MissingCount > 0)
        {
            return HeistFailure.NotEnoughAnts;
        }

        ColonyAnt leader = _crew.FindVeteran();
        leader.Promote();
        _purse.DropToGround(new Money(_crew.Lose(_tuning.CapoMergeCount - 1, leader)));

        return HeistFailure.None;
    }
}
