using System;
using System.Collections.Generic;
using System.Linq;

// 일개미를 간부로 올려 조를 짜 주고, 승진하는 값과 조의 수를 정한다.
public class CapoRanks
{
    private readonly HeistTuning _tuning;
    private readonly AntCrew _crew;
    private readonly HeistPurse _purse;
    private readonly List<CapoSquad> _squads = new();

    public IReadOnlyList<CapoSquad> Squads => _squads;
    public int Count => _squads.Count;
    public int Limit => _tuning.CapoLimit;

    // 조가 늘수록 비싸진다.
    public Money Cost
    {
        get
        {
            decimal cost = _tuning.CapoFirstCost;

            for (int i = 0; i < Count; i++)
            {
                cost *= _tuning.CapoCostGrowth;
            }

            return new Money(cost);
        }
    }

    // 조를 짜려면 더 있어야 하는 일개미 수다. 처음 받은 수만큼은 조에 넣지 않고 남긴다.
    public int MissingCount
    {
        get
        {
            int memberCount = _squads.Sum(squad => squad.Members.Count);
            int spareCount = _crew.Ants.Count - memberCount - _tuning.StartingWorkerCount;

            return Math.Max(0, _tuning.CapoMergeCount - Math.Min(spareCount, _crew.Ants.Count(IsReady)));
        }
    }

    public CapoRanks(HeistTuning tuning, AntCrew crew, HeistPurse purse)
    {
        _tuning = tuning;
        _crew = crew;
        _purse = purse;
    }

    // 돈을 빼고 살필 때의 까닭이다. 살 수 있으면 None이다.
    public HeistFailure CheckOffer()
    {
        if (Count >= Limit)
        {
            return HeistFailure.MaxReached;
        }

        return MissingCount > 0 ? HeistFailure.NotEnoughAnts : HeistFailure.None;
    }

    // 진화하고 가장 오래 일한 개미가 간부가 되고, 그다음 개미들이 조원이 된다.
    internal HeistFailure Promote()
    {
        HeistFailure failure = CheckOffer();

        if (failure != HeistFailure.None)
        {
            return failure;
        }

        if (!_purse.TryPay(Cost))
        {
            return HeistFailure.NotEnoughMoney;
        }

        var ants = _crew.Ants.Where(IsReady)
            .OrderBy(ant => ant.Evolution == AntEvolution.None)
            .ThenByDescending(ant => ant.CarryCount)
            .Take(_tuning.CapoMergeCount)
            .ToList();
        Form(FindFreeNumber(), ants[0], ants.Skip(1));

        return HeistFailure.None;
    }

    // 개미를 되살린 뒤에 부른다. 저장한 순서가 개미의 순서와 같다.
    internal void Restore(IReadOnlyList<HeistAntSnapshot> snapshots)
    {
        _squads.Clear();
        var saved = _crew.Ants.Zip(snapshots, (ant, snapshot) => (Ant: ant, snapshot.IsCapo, snapshot.SquadNumber))
            .ToList();

        foreach ((ColonyAnt Ant, bool IsCapo, int SquadNumber) capo in saved.Where(member => member.IsCapo && member.SquadNumber > 0))
        {
            Form(capo.SquadNumber, capo.Ant,
                saved.Where(member => !member.IsCapo && member.SquadNumber == capo.SquadNumber)
                    .Select(member => member.Ant));
        }

        // 조가 생기기 전에 저장한 간부는 조가 없는 일개미를 있는 만큼 받는다.
        foreach ((ColonyAnt Ant, bool IsCapo, int SquadNumber) capo in saved.Where(member => member.IsCapo && member.SquadNumber == 0))
        {
            Form(FindFreeNumber(), capo.Ant,
                saved.Where(member => !member.IsCapo && IsUnled(member.Ant))
                    .Take(_tuning.CapoMergeCount - 1)
                    .Select(member => member.Ant));
        }
    }

    // 함께 들거나 싸우는 중이 아닌, 조가 없는 일개미다.
    private static bool IsReady(ColonyAnt ant)
    {
        return IsUnled(ant) && ant.State is not (AntState.Lifting or AntState.Fighting);
    }

    private static bool IsUnled(ColonyAnt ant) => ant.Kind == ColonyAntKind.Worker && ant.Squad == null;

    private void Form(int number, ColonyAnt capo, IEnumerable<ColonyAnt> members)
    {
        CapoSquad squad = new(number, capo);

        foreach (ColonyAnt member in members.ToList())
        {
            squad.Enlist(member);
        }

        _squads.Add(squad);
    }

    private int FindFreeNumber()
    {
        int number = 1;

        while (_squads.Exists(squad => squad.Number == number))
        {
            number++;
        }

        return number;
    }
}
