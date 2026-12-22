using System;
using System.Collections.Generic;

// 개미들이 장물과 구멍 사이를 오가며 깨물고 나르고 함께 드는 일을 진행한다.
public class AntCrew
{
    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly LootTable _table;
    private readonly Predicate<Loot> _hasBiteSpot;
    private readonly List<ColonyAnt> _ants = new();
    private readonly List<ColonyAnt> _holeQueue = new();
    private double _holeBacklog;

    public IReadOnlyList<ColonyAnt> Ants => _ants;

    // 먼저 온 개미가 앞이다.
    public IReadOnlyList<ColonyAnt> HoleQueue => _holeQueue;

    public AntCrew(HeistPriceTable prices, CrewStats stats, LootTable table)
    {
        _prices = prices;
        _stats = stats;
        _table = table;
        _hasBiteSpot = loot => loot.BiterCount < _prices.Loots[(int)loot.Kind].BiteSpots;
    }

    public void Add(ColonyAntKind kind, StageSpec stage)
    {
        ColonyAnt ant = new(kind, 0d);
        ant.Return(_stats.CalculateWalkSeconds(ant, stage));
        _ants.Add(ant);
    }

    // 모두 빈 입으로 장물에 가는 길에 두고, 구멍부터 장물까지 고르게 흩는다.
    public void Restore(IReadOnlyList<HeistAntSnapshot> snapshots, StageSpec stage)
    {
        _ants.Clear();
        _holeQueue.Clear();

        for (int i = 0; i < snapshots.Count; i++)
        {
            ColonyAnt ant = new(snapshots[i].Kind, 0d);
            ant.Restore(snapshots[i]);
            ant.Return(_stats.CalculateWalkSeconds(ant, stage) * (i + 1) / snapshots.Count);
            _ants.Add(ant);
        }
    }

    // 이번에 구멍에 들어간 짐의 값을 돌려준다.
    public decimal Advance(double seconds, StageSpec stage)
    {
        _holeBacklog = Math.Min(
            _prices.Tuning.HoleBacklogLimit,
            _holeBacklog + (_stats.CalculateHoleRate() * seconds));

        foreach (ColonyAnt ant in _ants)
        {
            AdvanceAnt(ant, seconds, stage);
        }

        return DeliverQueue(stage);
    }

    // 짐을 물었거나 이미 드는 개미는 힘을 보태지 못한다.
    public double CalculateFreeStrength()
    {
        double strength = 0d;

        foreach (ColonyAnt ant in _ants)
        {
            if (IsFree(ant))
            {
                strength += _stats.CalculateLiftStrength(ant);
            }
        }

        return strength;
    }

    // 그 장물을 물던 개미부터 필요한 만큼만 부른다. 남은 깨물던 개미는 자리를 비운다.
    public void Rally(Loot loot, double liftSeconds)
    {
        double needed = loot.RemainingPieces;

        foreach (ColonyAnt ant in _ants)
        {
            if (needed > 0d && ant.Target == loot)
            {
                needed -= _stats.CalculateLiftStrength(ant);
                ant.Lift(liftSeconds);
            }
        }

        foreach (ColonyAnt ant in _ants)
        {
            if (needed > 0d && IsFree(ant))
            {
                needed -= _stats.CalculateLiftStrength(ant);
                ant.Lift(liftSeconds);
            }
        }

        Release(loot);
    }

    public void Release(Loot loot)
    {
        foreach (ColonyAnt ant in _ants)
        {
            if (ant.Target == loot)
            {
                ant.Wait();
            }
        }
    }

    private static bool IsFree(ColonyAnt ant)
    {
        return ant.State is AntState.Returning or AntState.Waiting or AntState.Biting;
    }

    private decimal DeliverQueue(StageSpec stage)
    {
        decimal delivered = 0m;

        while (_holeQueue.Count > 0 && _holeBacklog >= 1d)
        {
            ColonyAnt ant = _holeQueue[0];
            _holeQueue.RemoveAt(0);
            _holeBacklog -= 1d;
            delivered += ant.Deliver(_prices.Tuning.CarriesToEvolve);
            ant.Return(_stats.CalculateWalkSeconds(ant, stage));
        }

        return delivered;
    }

    private void AdvanceAnt(ColonyAnt ant, double seconds, StageSpec stage)
    {
        switch (ant.State)
        {
            case AntState.Returning when ant.Elapse(seconds):
                ant.Wait();
                break;
            case AntState.Waiting:
                StartBite(ant);
                break;
            case AntState.Biting when ant.Elapse(seconds):
                FinishBite(ant, stage);
                break;
            case AntState.Carrying when ant.Elapse(seconds):
                ant.Queue();
                _holeQueue.Add(ant);
                break;
            case AntState.Lifting when ant.Elapse(seconds):
                ant.Return(_stats.CalculateWalkSeconds(ant, stage));
                break;
        }
    }

    private void StartBite(ColonyAnt ant)
    {
        Loot loot = _table.FindBiteTarget(ant.Kind, _hasBiteSpot);

        if (loot != null)
        {
            ant.Bite(loot, _stats.CalculateBiteSeconds(ant, _prices.Loots[(int)loot.Kind]));
        }
    }

    private void FinishBite(ColonyAnt ant, StageSpec stage)
    {
        Loot loot = ant.Target;
        int pieces = loot.TakePieces(_stats.RollBiteAmount(ant));

        if (pieces == 0)
        {
            ant.Wait();
            return;
        }

        decimal cargoAmount = _stats.CalculateCargoAmount(pieces, _prices.Loots[(int)loot.Kind]);
        ant.Carry(cargoAmount, _stats.CalculateWalkSeconds(ant, stage));
    }
}
