using System;

// 개미가 모두 나서는 총공격의 힘 견주기와 싸움, 진 뒤의 회복을 진행한다.
public class TurfWar
{
    public const double FightSeconds = 8d;
    public const double RecoverySeconds = 30d;
    private const int SureLossPercent = 70; // 주인 힘의 이만큼까지는 반드시 진다
    private const int EvenPercent = 100; // 주인과 힘이 같으면 반반이고, 넘으면 반드시 이긴다
    private const double EvenChance = 0.5d;

    private readonly Turf _turf;
    private readonly AntCrew _crew;
    private readonly CrewStats _stats;
    private readonly Random _random;
    private bool _isWinning;

    public double FightRemainingSeconds { get; private set; }
    public double RecoveryRemainingSeconds { get; private set; }
    public bool IsFighting => FightRemainingSeconds > 0d;
    public bool IsRecovering => RecoveryRemainingSeconds > 0d;

    // 다 차지했으면 0이다.
    public int OwnerStrength => _turf.Next?.OwnerStrength ?? 0;

    // 창이 열려 있는 동안 매 프레임 묻는다.
    public int CrewStrength
    {
        get
        {
            int strength = 0;

            foreach (ColonyAnt ant in _crew.Ants)
            {
                strength += AntCrew.CanFight(ant) ? _stats.CalculateFightStrength(ant) : 0;
            }

            return strength;
        }
    }

    public FightOdds Odds
    {
        get
        {
            int scaledStrength = CrewStrength * EvenPercent;

            if (scaledStrength > OwnerStrength * EvenPercent)
            {
                return FightOdds.Winning;
            }

            return scaledStrength <= OwnerStrength * SureLossPercent ? FightOdds.Losing : FightOdds.Close;
        }
    }

    public TurfWar(Turf turf, AntCrew crew, CrewStats stats, Random random)
    {
        _stats = stats;
        _turf = turf;
        _crew = crew;
        _random = random;
    }

    public HeistFailure CheckStart()
    {
        if (_turf.Next == null)
        {
            return HeistFailure.MaxReached;
        }

        if (IsFighting)
        {
            return HeistFailure.Fighting;
        }

        if (IsRecovering)
        {
            return HeistFailure.Recovering;
        }

        return CrewStrength == 0 ? HeistFailure.NotEnoughAnts : HeistFailure.None;
    }

    // 승패는 화면에 보인 힘으로 여기서 정한다. 싸우는 동안 개미를 사도 바뀌지 않는다. 물고 있던 짐의 값을 돌려준다.
    internal decimal Start()
    {
        _isWinning = RollWin();
        FightRemainingSeconds = FightSeconds;

        return _crew.SendToFight();
    }

    internal void Advance(double seconds)
    {
        if (IsRecovering)
        {
            RecoveryRemainingSeconds = Math.Max(0d, RecoveryRemainingSeconds - seconds);

            if (!IsRecovering)
            {
                _crew.Heal();
            }
        }

        if (!IsFighting)
        {
            return;
        }

        FightRemainingSeconds = Math.Max(0d, FightRemainingSeconds - seconds);

        if (!IsFighting)
        {
            Finish();
        }
    }

    // 두 경계 사이에서는 힘에 비례해 고르게 오른다.
    private bool RollWin()
    {
        FightOdds odds = Odds;

        if (odds != FightOdds.Close)
        {
            return odds == FightOdds.Winning;
        }

        double percent = (double)CrewStrength * EvenPercent / OwnerStrength;
        double chance = EvenChance * (percent - SureLossPercent) / (EvenPercent - SureLossPercent);

        return _random.NextDouble() < chance;
    }

    private void Finish()
    {
        if (_isWinning)
        {
            _turf.Take();
        }
        else
        {
            RecoveryRemainingSeconds = RecoverySeconds;
        }

        _crew.ReturnFromFight(_turf.Current, !_isWinning);
    }
}
