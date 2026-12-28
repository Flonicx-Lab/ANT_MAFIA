using System.Collections.Generic;

// 간부가 차례로 제 조를 호령하게 하고, 호령이 끝나면 거둔다.
public class SquadCommand
{
    private readonly HeistTuning _tuning;
    private readonly AntCrew _crew;
    private readonly List<CapoSquad> _squads = new(); // 지금 호령을 받는 조다
    private int _lastNumber;
    private double _leftSeconds;

    public SquadCommand(HeistTuning tuning, AntCrew crew)
    {
        _tuning = tuning;
        _crew = crew;
    }

    internal void Advance(double seconds)
    {
        _leftSeconds -= seconds;

        if (_leftSeconds <= 0d)
        {
            Stop();
        }
    }

    // 새로 호령을 받은 조를 돌려준다. 간부가 없으면 비어 있다.
    internal IReadOnlyList<CapoSquad> Call(bool isEverySquad)
    {
        Stop();
        CapoSquad next = null;
        CapoSquad first = null;

        foreach (ColonyAnt ant in _crew.Ants)
        {
            if (!ant.IsCapo)
            {
                continue;
            }

            CapoSquad squad = ant.Squad;

            if (isEverySquad)
            {
                _squads.Add(squad);
            }

            first = PickLower(first, squad);
            next = squad.Number > _lastNumber ? PickLower(next, squad) : next;
        }

        if (!isEverySquad && first != null)
        {
            _squads.Add(next ?? first);
            _lastNumber = _squads[0].Number;
        }

        _squads.ForEach(squad => squad.IsCommanded = true);
        _leftSeconds = _tuning.CommandSeconds;

        return _squads;
    }

    private static CapoSquad PickLower(CapoSquad picked, CapoSquad squad)
    {
        return picked == null || squad.Number < picked.Number ? squad : picked;
    }

    private void Stop()
    {
        _squads.ForEach(squad => squad.IsCommanded = false);
        _squads.Clear();
    }
}
