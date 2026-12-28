using System;
using System.Collections.Generic;

// 장물을 통째로 들 수 있는 때와 드는 진행을 맡고, 처음 옮기는 종류는 박자만큼만 나아가게 한다.
public class LiftYard
{
    public const double BeatLeadSeconds = 1.2d; // 모여들고 들썩이는 화면 시간이다
    private const double MoonLeadSeconds = 3.105d; // 구멍에서 달까지 달려올 만큼 두 박자를 더 기다린다
    private const double BeatStepSeconds = 0.25d;
    private const double MoonStepSeconds = 0.85d; // 먼 길을 뛰어넘지 않고 다음 박자까지 이어 걷는다
    private const double BeatTipSeconds = 0.5d; // 구멍 앞에서 기우는 화면 시간이다
    public const double SlipSeconds = 0.5d; // 구멍을 넓힌 뒤 걸려 있던 장물이 미끄러져 들어가는 시간이다
    private const double RevealPieceRatio = 0.5d; // 진짜 장물과 달은 이만큼 남았을 때 들 수 있다
    private const double TreasureCrewRatio = 3d; // 진짜 장물에는 필요한 힘보다 많이 불러 다 함께 훔친다
    private const double WeightPower = 3d; // 온전할수록 이만큼 가파르게 무거워, 절반보다 많으면 센 무리만 든다

    // 절반 남은 장물을 드는 힘이다. 그 종류를 여는 때의 빈 개미가 들 만한 값으로 재서 정했다.
    // 특수한 물건 가운데 병은 늘 온전해서 여덟 배인 15가 든다. 식탁보의 일개미는 16마리까지다. 현금 가방의 칸은 쓰지 않는다.
    private static readonly double[] s_halfStrengths = { 2d, 10d, 45d, 150d, 300d, 4d, 1.875d, 60d, 0d };
    private static readonly int[] s_beatCounts = { 4, 5, 6, 7, 8 }; // LootKind 순서다. 8번이 10초 안에 끝난다

    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly AntCrew _crew;
    private readonly LootTable _table;
    private readonly Action<Loot, int> _onArrived;
    private readonly HashSet<LootKind> _liftedKinds = new();
    private bool _isBeatRequired;

    public IReadOnlyCollection<LootKind> LiftedKinds => _liftedKinds;

    // 달이 이만큼 남았을 때 들 수 있다. 사슴벌레가 떠받치면 오른다.
    public double MoonRevealRatio { get; internal set; } = RevealPieceRatio;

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
        Action<Loot, int> onArrived)
    {
        _prices = prices;
        _stats = stats;
        _crew = crew;
        _table = table;
        _onArrived = onArrived;
    }

    public static int GetBeatCount(LootKind kind) => s_beatCounts[(int)kind];

    // 누른 뒤 첫 박자를 세기 시작할 때까지다.
    public static double GetLeadSeconds(LootKind kind) => kind == LootKind.Moon ? MoonLeadSeconds : BeatLeadSeconds;

    // 온전한 것을 통째로 드는 데 필요한 힘이다.
    public static double GetWholeStrength(LootKind kind)
    {
        return s_halfStrengths[(int)kind] * Math.Pow(1d / RevealPieceRatio, WeightPower);
    }

    internal void RequireBeat() => _isBeatRequired = true;

    public bool HasLifted(LootKind kind) => _liftedKinds.Contains(kind);

    internal void Restore(IReadOnlyList<LootKind> liftedKinds)
    {
        foreach (LootKind kind in liftedKinds ?? Array.Empty<LootKind>())
        {
            Remember(kind);
        }
    }

    public bool CanLift(Loot loot)
    {
        // 싸우는 동안 산 개미가 장물을 들고 나서지 않게 한다.
        if (loot.IsBeingLifted || loot.IsJammed || loot.RemainingPieces == 0 || _crew.IsFighting)
        {
            return false;
        }

        double strength = _crew.CalculateFreeStrength();

        // 기다리는 장물은 그 뒤에 힘이 줄어도 누르면 들린다. 아무도 못 드는 채로 남지 않게 한다.
        if (loot.IsKept)
        {
            return strength > 0d;
        }

        return IsAllowed(loot) && CalculateNeededStrength(loot) <= strength;
    }

    // 박자는 한 번에 하나만 맞출 수 있다.
    internal HeistFailure Start(Loot loot, StageSpec stage)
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
            loot.StartBeatLift(liftSeconds, GetLeadSeconds(loot.Kind));
        }
        else
        {
            loot.StartLift(liftSeconds);
        }

        double crewRatio = loot.IsTreasure ? TreasureCrewRatio : 1d;
        _crew.Rally(loot, CalculateNeededStrength(loot) * crewRatio, liftSeconds);

        return HeistFailure.None;
    }

    // 연쇄로 드는 것은 누를 필요가 없어야 하므로, 박자를 맞춰야 하는 종류는 들지 않는다.
    internal bool StartChained(Loot loot, StageSpec stage)
    {
        return !NeedsBeat(loot.Kind) && _stats.FitsHole(loot.Kind) && Start(loot, stage) == HeistFailure.None;
    }

    // 마지막 박자는 구멍에 다 들어갈 때까지 연다.
    internal void AdvanceBeat(bool isLastBeat)
    {
        Loot loot = BeatLoot;
        loot?.Grant(isLastBeat ? loot.LiftSeconds : GetStepSeconds(loot.Kind));
    }

    // 달을 내려놓고 처음부터 다시 든다.
    internal void RestartBeat()
    {
        Loot loot = BeatLoot;

        if (loot == null)
        {
            return;
        }

        loot.StartBeatLift(loot.LiftSeconds, GetLeadSeconds(loot.Kind));
        _crew.RestartLift(loot, loot.LiftSeconds);
    }

    // 총공격이 들기보다 먼저다. 들던 개미는 부른 쪽이 싸움에 보낸다.
    internal void PutDownAll()
    {
        foreach (Loot loot in _table.Loots)
        {
            if (loot.IsBeingLifted || loot.IsJammed)
            {
                loot.PutDown();
            }
        }
    }

    // 개미보다 먼저 부른다. 장물과 드는 개미가 같은 만큼 흘러야 한다.
    internal void Step(double seconds)
    {
        foreach (Loot loot in _table.Loots)
        {
            if (loot.IsBeingLifted)
            {
                loot.Step(seconds);
            }
        }
    }

    internal void Advance(double seconds, int stageIndex)
    {
        foreach (Loot loot in _table.Loots)
        {
            if (loot.IsBeingLifted)
            {
                Finish(loot);
                continue;
            }

            if (loot.IsJammed)
            {
                SlipIfFits(loot);
                continue;
            }

            loot.AdvanceLiftable(CanLift(loot), seconds);
            KeepForPlayer(loot);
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

    // 누른 장물은 바로, 한 번 훔친 종류는 붉은 빛이 보일 만큼 기다렸다 저절로 든다. 달은 눌러야만 든다.
    // 구멍에 걸릴 장물은 저절로 들지 않는다.
    internal void LiftIfReady(Loot loot, int stageIndex)
    {
        bool isAutoReady = (HasLifted(loot.Kind) || SideLoot.IsSide(loot.Kind)) && _stats.FitsHole(loot.Kind)
            && loot.LiftableSeconds >= _prices.Tuning.BossDelaySeconds;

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
        return GetLeadSeconds(kind) + (GetBeatCount(kind) * GetStepSeconds(kind)) + BeatTipSeconds;
    }

    private static double GetStepSeconds(LootKind kind) => kind == LootKind.Moon ? MoonStepSeconds : BeatStepSeconds;

    private bool NeedsBeat(LootKind kind) => _isBeatRequired && !SideLoot.IsSide(kind) && !_liftedKinds.Contains(kind);

    // 이만큼 남으면 s_halfStrengths의 힘으로 든다.
    private double CalculateHalfPieces(Loot loot)
    {
        double ratio = loot.Kind == LootKind.Moon ? MoonRevealRatio : RevealPieceRatio;

        return _prices.Loots[(int)loot.Kind].Pieces * ratio;
    }

    // 훔치기 전에는 절반 남은 진짜 장물과 달만 든다. 한 번 훔친 종류는 힘만 되면 얼마가 남았든 든다.
    private bool IsAllowed(Loot loot)
    {
        if (SideLoot.IsSide(loot.Kind))
        {
            return IsSideAllowed(loot);
        }

        bool isPrize = loot.IsTreasure || loot.Kind == LootKind.Moon;

        return HasLifted(loot.Kind) || (isPrize && loot.RemainingPieces <= CalculateHalfPieces(loot));
    }

    // 치즈와 벌집은 놓자마자 들려 가면 쓸모가 없어 절반까지는 남겨 둔다.
    private bool IsSideAllowed(Loot loot)
    {
        if (SideLoot.IsSealed(loot.Kind))
        {
            return SideLoot.IsWholeOnly(loot.Kind);
        }

        return HasLifted(SideLoot.GetHome(loot.Kind)) && loot.RemainingPieces <= CalculateHalfPieces(loot);
    }

    private double CalculateNeededStrength(Loot loot)
    {
        return s_halfStrengths[(int)loot.Kind]
            * Math.Pow(loot.RemainingPieces / CalculateHalfPieces(loot), WeightPower);
    }

    // 자물쇠를 부순 가방도 훔친 것으로 친다.
    internal void Remember(LootKind kind)
    {
        _liftedKinds.Add(kind);
        _table.Treasures.MarkStolen(kind);
    }

    // 들 수 있게 된 달과 진짜 장물은 더 뜯지 않고 플레이어를 기다린다.
    private void KeepForPlayer(Loot loot)
    {
        bool isForPlayer = loot.IsTreasure || (_isBeatRequired && loot.Kind == LootKind.Moon);

        if (isForPlayer && !loot.IsKept && CanLift(loot))
        {
            loot.Keep();
            _crew.Release(loot);
        }
    }

    private void Finish(Loot loot)
    {
        if (!loot.AdvanceLift())
        {
            return;
        }

        if (!_stats.FitsHole(loot.Kind))
        {
            loot.Jam();
            _crew.Dismiss(loot);
            return;
        }

        Remember(loot.Kind);
        _onArrived(loot, loot.TakePieces(loot.RemainingPieces));
    }

    private void SlipIfFits(Loot loot)
    {
        if (_stats.FitsHole(loot.Kind))
        {
            loot.StartLift(SlipSeconds);
        }
    }
}
