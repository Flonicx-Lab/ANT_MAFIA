using System;
using System.Collections.Generic;
using System.Linq;

// 개미들이 장물과 구멍 사이를 오가며 깨물고 나르고 함께 드는 일을 진행한다.
public class AntCrew
{
    private const double ReturningDistance = 1000d; // 놓는 자리 수보다 크다

    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly LootTable _table;
    private readonly Predicate<Loot> _hasBiteSpot;
    private readonly List<ColonyAnt> _ants = new();
    private readonly List<ColonyAnt> _holeQueue = new();
    private readonly SlideLane _slide = new();
    private readonly bool[] _isLuredByKind = new bool[Enum.GetValues(typeof(ColonyAntKind)).Length];
    private double _holeBacklog;
    private double _holeBlockedSeconds;

    public IReadOnlyList<ColonyAnt> Ants => _ants;

    // 먼저 온 개미가 앞이다.
    public IReadOnlyList<ColonyAnt> HoleQueue => _holeQueue;

    public IReadOnlyList<SlideCargo> SlideCargos => _slide.Cargos;

    // 개미가 물고 있거나 미끄럼틀 위에 있는 짐의 값이다.
    public decimal CarriedAmount => _ants.Sum(ant => ant.CargoAmount) + _slide.Cargos.Sum(cargo => cargo.Amount);

    // 달을 드는 개미만 움직인다. 나머지는 멈춰 달을 본다.
    public bool IsWatching { get; set; }

    public bool IsFighting => _ants.Exists(ant => ant.State == AntState.Fighting);

    public bool IsHoleBlocked => _holeBlockedSeconds > 0d;

    public LootAura Aura { get; }

    // 작은 구멍이 깨문 조각을 받았으면 참이다. 없으면(null) 모두 구멍까지 나른다.
    public Func<Loot, decimal, int, bool> TrySendBelow { get; set; }

    // 짐 하나가 큰 구멍에 들어갔다. 값은 조각 수다.
    public event Action<int> Delivered;

    // 자물쇠를 다 부쉈다.
    public event Action<Loot> LockBroken;

    public AntCrew(HeistPriceTable prices, CrewStats stats, LootTable table)
    {
        _prices = prices;
        _stats = stats;
        _table = table;
        Aura = new LootAura(table, prices.Tuning);
        _hasBiteSpot = loot => loot.BiterCount < _prices.Loots[(int)loot.Kind].BiteSpots;
    }

    public void Add(ColonyAntKind kind, StageSpec stage)
    {
        ColonyAnt ant = new(kind, 0d);
        ant.Return(_stats.CalculateReturnSeconds(ant, stage));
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
            ant.Return(_stats.CalculateReturnSeconds(ant, stage) * (i + 1) / snapshots.Count);
            _ants.Add(ant);
        }
    }

    // 이번에 구멍에 들어간 짐의 값을 웃돈까지 붙여 돌려준다.
    public decimal Advance(double seconds, StageSpec stage)
    {
        if (IsWatching)
        {
            _ants.ForEach(ant => AdvanceLift(ant, stage));
            return 0m;
        }

        _holeBacklog = Math.Min(
            _prices.Tuning.HoleBacklogLimit,
            _holeBacklog + (_stats.CalculateHoleRate(IsHoleBlocked) * seconds));
        _holeBlockedSeconds = Math.Max(0d, _holeBlockedSeconds - seconds);

        Aura.Advance(seconds);
        FollowAroma();

        foreach (ColonyAnt ant in _ants)
        {
            AdvanceAnt(ant, seconds, stage);
        }

        _slide.Advance(seconds, _holeQueue.Count);

        return DeliverQueue(stage);
    }

    // 겹쳐 들어오면 시간을 더하지 않고 긴 쪽만 남겨, 잇달아 들어도 구멍이 오래 멈추지 않는다.
    public void BlockHole(double seconds)
    {
        if (seconds <= 0d)
        {
            return;
        }

        _holeBlockedSeconds = Math.Max(_holeBlockedSeconds, seconds);
        _holeBacklog = 0d;
    }

    // 함께 들거나 싸우는 중이 아닌 일개미만 합칠 수 있고, 처음 받은 수만큼은 남긴다.
    public int CountExpendable()
    {
        int spare = Math.Max(0, _ants.Count - _prices.Tuning.StartingWorkerCount);

        return Math.Min(spare, _ants.Count(IsExpendable));
    }

    // 합칠 수 있는 개미 가운데 가장 오래 일한 개미다. 진화한 개미가 먼저고, 같으면 먼저 온 개미다.
    public ColonyAnt FindVeteran()
    {
        return _ants.Where(IsExpendable)
            .OrderBy(ant => ant.Evolution == AntEvolution.None)
            .ThenByDescending(ant => ant.CarryCount)
            .First();
    }

    // 진화하지 않은 개미부터, 그중에서는 나중에 온 개미부터 간부에게 합쳐져 사라진다. 물고 있던 짐의 값을 돌려준다.
    public decimal Lose(int count, ColonyAnt leader)
    {
        var lost = Enumerable.Reverse(_ants)
            .Where(IsExpendable)
            .OrderBy(ant => ant.Evolution != AntEvolution.None)
            .Take(count)
            .ToList();

        foreach (ColonyAnt ant in lost)
        {
            LeaveQueue(ant);
            ant.Wait();
            ant.Follow(leader);
            _ants.Remove(ant);
        }

        return lost.Sum(ant => ant.CargoAmount);
    }

    // 장물을 들던 개미도 내려놓고 나선다.
    public static bool CanFight(ColonyAnt ant) => ant.State != AntState.Fighting;

    // 물고 있던 짐의 값을 돌려준다. 들던 장물은 부른 쪽이 먼저 내려놓는다.
    public decimal SendToFight()
    {
        decimal dropped = 0m;

        foreach (ColonyAnt ant in _ants)
        {
            if (CanFight(ant))
            {
                LeaveQueue(ant);
                dropped += ant.Fight();
            }
        }

        return dropped;
    }

    // 싸운 개미만 돌아온다. 그동안 새로 산 개미는 하던 일을 한다.
    public void ReturnFromFight(StageSpec stage, bool isBruised)
    {
        foreach (ColonyAnt ant in _ants)
        {
            if (ant.State != AntState.Fighting)
            {
                continue;
            }

            if (isBruised)
            {
                ant.Bruise();
            }

            ant.Return(_stats.CalculateReturnSeconds(ant, stage));
        }
    }

    public void Heal() => _ants.ForEach(ant => ant.Heal());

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

    // 유형을 가리지 않고 가까운 개미부터 필요한 만큼만 부른다. 남은 깨물던 개미는 자리를 비운다.
    public void Rally(Loot loot, double needed, double liftSeconds)
    {
        var nearestAnts = _ants
            .Where(IsFree)
            .OrderBy(ant => CalculateDistance(ant, loot))
            .ToList();

        foreach (ColonyAnt ant in nearestAnts)
        {
            if (needed <= 0d)
            {
                break;
            }

            needed -= _stats.CalculateLiftStrength(ant);
            ant.Lift(loot, liftSeconds);
        }

        Release(loot);
    }

    // 박자를 놓치면 받치던 개미가 그대로 처음부터 다시 든다.
    public void RestartLift(Loot loot, double liftSeconds)
    {
        foreach (ColonyAnt ant in _ants)
        {
            if (ant.LiftedLoot == loot)
            {
                ant.Lift(loot, liftSeconds);
            }
        }
    }

    // 판이 끝나면 시간이 멈추므로, 받치던 개미를 여기서 놓아준다.
    public void Dismiss(Loot loot)
    {
        foreach (ColonyAnt ant in _ants)
        {
            if (ant.LiftedLoot == loot)
            {
                ant.Wait();
            }
        }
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

    private static bool IsExpendable(ColonyAnt ant)
    {
        return ant.Kind == ColonyAntKind.Worker && !ant.IsCapo
            && ant.State is not (AntState.Lifting or AntState.Fighting);
    }

    // 미끄럼틀의 짐이 줄에서 빠진 개미를 기다리지 않게 한다.
    private void LeaveQueue(ColonyAnt ant)
    {
        if (_holeQueue.Remove(ant))
        {
            _slide.LetAntPass();
        }
    }

    // 황금 장물은 조각이 모두 금빛이라 행운으로 치지 않는다.
    private static BiteLuck FindLuck(Loot loot, bool isGolden, bool isBig)
    {
        if (loot.IsGolden)
        {
            return BiteLuck.None;
        }

        return (isGolden ? BiteLuck.Golden : BiteLuck.None) | (isBig ? BiteLuck.Big : BiteLuck.None);
    }

    private static bool IsFree(ColonyAnt ant)
    {
        return ant.State is AntState.Returning or AntState.Waiting or AntState.Biting;
    }

    // 장물 곁의 개미는 놓는 자리 번호의 차이로, 돌아오는 개미는 그 뒤에 남은 시간으로 견준다.
    private static double CalculateDistance(ColonyAnt ant, Loot loot)
    {
        if (ant.Target == loot)
        {
            return -1d;
        }

        return ant.State == AntState.Returning
            ? ReturningDistance + ant.RemainingSeconds
            : Math.Abs(ant.LastSpotIndex - loot.SpotIndex);
    }

    private decimal DeliverQueue(StageSpec stage)
    {
        decimal delivered = 0m;
        decimal priceRatio = _stats.Cards.PriceRatio;

        while ((_holeQueue.Count > 0 || _slide.IsNext) && _holeBacklog >= 1d)
        {
            _holeBacklog -= 1d;

            if (_slide.IsNext)
            {
                Delivered?.Invoke(_slide.NextPieces);
                delivered += _slide.TakeNext(priceRatio);
                continue;
            }

            ColonyAnt ant = _holeQueue[0];
            _holeQueue.RemoveAt(0);
            _slide.LetAntPass();
            int pieces = ant.CargoPieces;
            delivered += ant.Deliver(_prices.Tuning.CarriesToEvolve, priceRatio);
            ant.Return(_stats.CalculateReturnSeconds(ant, stage));
            Delivered?.Invoke(pieces);
        }

        return delivered;
    }

    private void AdvanceAnt(ColonyAnt ant, double seconds, StageSpec stage)
    {
        switch (ant.State)
        {
            case AntState.Returning when ant.Elapse(seconds * CalculateWalkPace(ant)):
                ant.Wait();
                break;
            case AntState.Waiting:
                StartBite(ant);
                break;
            case AntState.Biting when ant.Kind == ColonyAntKind.Winged && !ant.Target.IsReachable:
                ant.Wait();
                break;
            case AntState.Biting when ant.Target.IsReachable && !ant.IsOutOfReach
                && ant.Elapse(seconds * _stats.CalculateBitePace(ant)):
                FinishBite(ant, stage);
                break;
            case AntState.Carrying when ant.IsBoundForSlide && ant.Elapse(seconds * CalculateWalkPace(ant)):
                DropOnSlide(ant, stage);
                break;
            case AntState.Carrying when !ant.IsBoundForSlide && ant.Elapse(seconds * CalculateWalkPace(ant)):
                ant.Queue();
                _holeQueue.Add(ant);
                break;
            case AntState.Lifting:
                AdvanceLift(ant, stage);
                break;
        }
    }

    private void AdvanceLift(ColonyAnt ant, StageSpec stage)
    {
        if (ant.State == AntState.Lifting && ant.Elapse(ant.LiftedLoot.StepSeconds))
        {
            ant.Return(_stats.CalculateReturnSeconds(ant, stage));
        }
    }

    // 돌아가는 개미는 아직 장물을 고르지 않았으므로, 지금 고른다면 냄새가 닿는 장물인지로 본다.
    private void FollowAroma()
    {
        for (int i = 0; i < _isLuredByKind.Length; i++)
        {
            Loot target = _table.FindBiteTarget((ColonyAntKind)i, _hasBiteSpot);
            _isLuredByKind[i] = target != null && Aura.IsSmelled(target);
        }
    }

    private double CalculateWalkPace(ColonyAnt ant)
    {
        double pace = _stats.Cards.WalkPace * ant.WorkPace * (ant.IsHoneyed ? _prices.Tuning.HoneySpeedRatio : 1d);
        bool isLured = ant.State == AntState.Returning && _isLuredByKind[(int)ant.Kind];

        return isLured ? pace * _prices.Tuning.AromaSpeedRatio : pace;
    }

    // 돈은 짐이 구멍에 들어간 뒤에 생긴다. 개미는 구멍까지 가지 않고 바로 돌아간다.
    private void DropOnSlide(ColonyAnt ant, StageSpec stage)
    {
        int pieces = ant.CargoPieces;
        _slide.Add(ant.Deliver(_prices.Tuning.CarriesToEvolve), _prices.Tuning.SlideRollSeconds, pieces);
        ant.Return(_stats.CalculateReturnSeconds(ant, stage) * _prices.Tuning.SlideWalkRatio);
    }

    private void StartBite(ColonyAnt ant)
    {
        Loot loot = FindRushTarget() ?? _table.FindBiteTarget(ant.Kind, _hasBiteSpot);

        if (loot != null)
        {
            ant.Bite(loot, _stats.CalculateBiteSeconds(ant, _prices.Loots[(int)loot.Kind]));
        }
    }

    // 총공격 중에는 유형을 가리지 않고 그 장물의 뜯는 자리부터 채운다.
    private Loot FindRushTarget()
    {
        Loot rush = _stats.Cards.RushLoot;

        return rush != null && rush.IsReachable && !rush.IsBeingLifted && rush.RemainingPieces > 0 && _hasBiteSpot(rush)
            ? rush
            : null;
    }

    // 다른 장물을 깨물던 개미가 자리를 비운다.
    public void AbandonBitesExcept(Loot loot)
    {
        foreach (ColonyAnt ant in _ants)
        {
            if (ant.State == AntState.Biting && ant.Target != loot)
            {
                ant.Wait();
            }
        }
    }

    private void FinishBite(ColonyAnt ant, StageSpec stage)
    {
        Loot loot = ant.Target;
        int biteAmount = _stats.RollBiteAmount(ant, out bool isCritical);
        int pieces = loot.TakePieces(biteAmount);

        if (pieces == 0)
        {
            ant.Wait();
            return;
        }

        if (SideLoot.IsLocked(loot.Kind))
        {
            ant.Wait();

            if (loot.RemainingPieces == 0)
            {
                LockBroken?.Invoke(loot);
            }

            return;
        }

        if (loot.Kind == LootKind.Hive)
        {
            Aura.Spill(loot);
        }

        if (Aura.IsHoneyed(loot))
        {
            ant.StepOnHoney();
        }

        LootSpec spec = _prices.Loots[(int)loot.Kind];
        decimal cargoAmount = _stats.CalculateCargoAmount(pieces, loot, spec, out bool isGolden);

        if (TrySendBelow != null && TrySendBelow(loot, cargoAmount, pieces))
        {
            ant.Carry(pieces, cargoAmount, 0d);
            ant.Deliver(_prices.Tuning.CarriesToEvolve);
            ant.Wait();
            return;
        }

        double carrySeconds = _stats.CalculateCarrySeconds(ant, stage, spec);

        if (!_stats.UsesSlide(ant, loot))
        {
            ant.Carry(pieces, cargoAmount, carrySeconds);
            // 남은 조각이 모자라 다른 때만큼만 뜯었으면 급소를 문 티가 나지 않는다.
            bool isBig = isCritical && pieces > biteAmount / _prices.Tuning.CritMultiplier;
            ant.Mark(FindLuck(loot, isGolden, isBig));
            return;
        }

        ant.Carry(pieces, cargoAmount, carrySeconds * _prices.Tuning.SlideWalkRatio);
        ant.HeadForSlide();
    }
}
