using System;
using System.Collections.Generic;

// 장물을 통째로 드는 시작과 진행을 맡고, 처음 옮기는 종류는 박자만큼만 나아가게 한다.
public class LiftYard
{
    public const double BeatLeadSeconds = 1.2d; // 모여들고 들썩이는 화면 시간이다
    private const double BeatStepSeconds = 0.25d;
    private const double BeatTipSeconds = 0.5d; // 구멍 앞에서 기우는 화면 시간이다
    private static readonly int[] s_beatCounts = { 4, 5, 6, 7, 8 }; // LootKind 순서다. 8번이 10초 안에 끝난다

    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly AntCrew _crew;
    private readonly LootTable _table;
    private readonly CrewLevels _levels;
    private readonly Action<Loot, int> _onArrived;
    private readonly HashSet<LootKind> _liftedKinds = new();
    private bool _isBeatRequired;

    public IReadOnlyCollection<LootKind> LiftedKinds => _liftedKinds;

    // 지정하지 않았는데 저절로 든 횟수다.
    public int AutoLiftCount { get; private set; }

    public Loot BeatLoot
    {
        get
        {
            foreach (Loot loot in _table.Loots)
            {
                if (loot.IsBeingLifted && loot.IsBeatLift && loot.RemainingPieces > 0)
                {
                    return loot;
                }
            }

            return null;
        }
    }

    public LiftYard(HeistPriceTable prices, CrewStats stats, AntCrew crew, LootTable table,
        CrewLevels levels, Action<Loot, int> onArrived)
    {
        _prices = prices;
        _stats = stats;
        _crew = crew;
        _table = table;
        _levels = levels;
        _onArrived = onArrived;
    }

    public static int GetBeatCount(LootKind kind) => s_beatCounts[(int)kind];

    public void RequireBeat() => _isBeatRequired = true;

    public bool HasLifted(LootKind kind) => _liftedKinds.Contains(kind);

    public void Restore(IReadOnlyList<LootKind> liftedKinds)
    {
        if (liftedKinds != null)
        {
            _liftedKinds.UnionWith(liftedKinds);
        }
    }

    public bool CanLift(Loot loot)
    {
        return !loot.IsBeingLifted && loot.RemainingPieces > 0
            && loot.RemainingPieces <= _crew.CalculateFreeStrength();
    }

    // 박자는 한 번에 하나만 맞출 수 있다.
    public HeistFailure Start(Loot loot, StageSpec stage)
    {
        bool isBeat = NeedsBeat(loot.Kind);

        if (!CanLift(loot) || (isBeat && BeatLoot != null))
        {
            return HeistFailure.NotLiftable;
        }

        double liftSeconds = isBeat
            ? CalculateBeatLiftSeconds(loot.Kind)
            : _stats.CalculateLiftSeconds(stage, _prices.Loots[(int)loot.Kind]);

        if (isBeat)
        {
            loot.StartBeatLift(liftSeconds, BeatLeadSeconds);
        }
        else
        {
            loot.StartLift(liftSeconds);
        }

        _crew.Rally(loot, liftSeconds);

        return HeistFailure.None;
    }

    // 연쇄로 드는 것은 누를 필요가 없어야 하므로, 박자를 맞춰야 하는 종류는 들지 않는다.
    public bool StartChained(Loot loot, StageSpec stage)
    {
        return !NeedsBeat(loot.Kind) && Start(loot, stage) == HeistFailure.None;
    }

    // 마지막 박자는 구멍에 다 들어갈 때까지 연다.
    public void AdvanceBeat(bool isLastBeat)
    {
        Loot loot = BeatLoot;
        loot?.Grant(isLastBeat ? loot.LiftSeconds : BeatStepSeconds);
    }

    // 달을 내려놓고 처음부터 다시 든다.
    public void RestartBeat()
    {
        Loot loot = BeatLoot;

        if (loot == null)
        {
            return;
        }

        loot.StartBeatLift(loot.LiftSeconds, BeatLeadSeconds);
        _crew.RestartLift(loot, loot.LiftSeconds);
    }

    // 개미보다 먼저 부른다. 장물과 드는 개미가 같은 만큼 흘러야 한다.
    public void Step(double seconds)
    {
        foreach (Loot loot in _table.Loots)
        {
            if (loot.IsBeingLifted)
            {
                loot.Step(seconds);
            }
        }
    }

    public void Advance(double seconds, int stageIndex)
    {
        foreach (Loot loot in _table.Loots)
        {
            if (loot.IsBeingLifted)
            {
                Finish(loot);
                continue;
            }

            loot.AdvanceLiftable(CanLift(loot), seconds);
            KeepMoon(loot);
            LiftIfReady(loot, stageIndex);
        }

        foreach (Loot loot in _table.Loots)
        {
            if (loot.RemainingPieces == 0)
            {
                _crew.Release(loot);
            }
        }

        _table.RemoveEmpty();
    }

    // 지정한 장물은 바로, 저절로 드는 장물은 붉은 빛이 보일 만큼 기다렸다 든다.
    // 달과 박자로 처음 옮기는 장물은 플레이어가 눌러야 든다.
    public void LiftIfReady(Loot loot, int stageIndex)
    {
        bool isAuto = !NeedsBeat(loot.Kind) && (_levels.GetCount(HeistPurchase.Boss) > 0
            || stageIndex >= _prices.Loots[(int)loot.Kind].AutoLiftStageIndex);
        bool isAutoReady = isAuto && loot.LiftableSeconds >= _prices.Tuning.BossDelaySeconds;

        if (loot.Kind == LootKind.Moon || (!loot.IsMarked && !isAutoReady))
        {
            return;
        }

        if (Start(loot, _prices.Stages[stageIndex]) == HeistFailure.None && !loot.IsMarked)
        {
            AutoLiftCount++;
        }
    }

    private static double CalculateBeatLiftSeconds(LootKind kind)
    {
        return BeatLeadSeconds + (GetBeatCount(kind) * BeatStepSeconds) + BeatTipSeconds;
    }

    private bool NeedsBeat(LootKind kind) => _isBeatRequired && !_liftedKinds.Contains(kind);

    // 들 수 있게 된 달은 더 뜯지 않고 플레이어를 기다린다.
    private void KeepMoon(Loot loot)
    {
        if (_isBeatRequired && loot.Kind == LootKind.Moon && !loot.IsKept && CanLift(loot))
        {
            loot.Keep();
            _crew.Release(loot);
        }
    }

    private void Finish(Loot loot)
    {
        int pieces = loot.AdvanceLift();

        if (pieces == 0)
        {
            return;
        }

        _liftedKinds.Add(loot.Kind);
        _onArrived(loot, pieces);
    }
}
