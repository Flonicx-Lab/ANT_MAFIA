using System;
using System.Collections.Generic;

// 켜진 카드의 주기와 효과, 시너지를 진행한다. 돈은 조각이 구멍에 닿은 뒤에 넘긴다.
public class CardSkills
{
    private readonly HeistPriceTable _prices;
    private readonly CardLoadout _cards;
    private readonly CrewStats _stats;
    private readonly AntCrew _crew;
    private readonly LootTable _table;
    private readonly CardShock _shock;
    private readonly SquadCommand _command;
    private readonly CardFlights _flights = new();
    private readonly Dictionary<CardKind, double> _elapsedByCard = new();
    private double _chargeLeftSeconds;
    private double _chargeTotalSeconds;
    private double _crackLeftSeconds;

    // 조각이 구멍에 닿아 바닥 돈이 될 값과 조각 수를 알린다.
    public event Action<decimal, int> Arrived;

    // 눈에 보일 일이 생긴 카드와 그 장물이다. 새총과 낙하는 장물에서 조각이 날아간다.
    public event Action<CardKind, Loot> Fired;

    // 간부가 제 조를 호령했다.
    public event Action<CapoSquad> Commanded;

    public event Action<SynergyKind> SynergyActivated;

    public CardTunnels Tunnels { get; }
    public decimal FlyingAmount => _flights.FlyingAmount;
    public bool IsCharging => _cards.Has(CardKind.EndlessMarch) || _chargeLeftSeconds > 0d;
    public bool IsCracked => _crackLeftSeconds > 0d;

    // 금이 간 자리의 장물이다. 금이 없으면 마지막 값이 남는다.
    public Loot CrackedLoot { get; private set; }

    private HeistTuning Tuning => _cards.Tuning;

    public CardSkills(HeistPriceTable prices, CrewStats stats, AntCrew crew, LootTable table, LiftYard lifts)
    {
        _prices = prices;
        _cards = stats.Cards;
        _stats = stats;
        _crew = crew;
        _table = table;
        _shock = new CardShock(_cards, table, lifts);
        _command = new SquadCommand(_cards.Tuning, crew);
        Tunnels = new CardTunnels(_cards.Tuning.TunnelPerSecond);
        crew.TrySendBelow = TrySendBelow;
        crew.Delivered += OnCrewDelivered;
    }

    internal void Advance(double seconds, CardActives actives)
    {
        Deliver(_flights.Advance(seconds));
        ActivateSynergies();
        AdvanceCharge(seconds);
        _crackLeftSeconds = Math.Max(0d, _crackLeftSeconds - seconds);
        double crackPace = IsCracked ? Tuning.CrackBiteRatio : 1d;
        _cards.SetPace(CalculateWalkPace() * actives.WalkPace, crackPace * actives.BitePace);
        AdvanceRaid(seconds);
        AdvanceShot(seconds);
        AdvanceTunnels(seconds);
        AdvanceCommand(seconds);
    }

    // 판이 끝날 때 날아가던 조각을 모두 내려놓는다.
    internal void Land() => Deliver(_flights.Advance(double.MaxValue));

    internal void Strike(Loot arrived, StageSpec stage) => _shock.Strike(arrived, stage, OnShockBroken);

    private void Deliver((decimal Amount, int Pieces) arrived)
    {
        if (arrived.Pieces > 0)
        {
            Arrived?.Invoke(arrived.Amount, arrived.Pieces);
        }
    }

    private void ActivateSynergies()
    {
        Activate(SynergyKind.SugarRush, CardKind.Charge, AntEvolution.Sugar);
        Activate(SynergyKind.StickyCrumbs, CardKind.Slingshot, AntEvolution.Sticky);
        Activate(SynergyKind.Earthquake, CardKind.Domino, AntEvolution.Merchant);
        Activate(SynergyKind.Crack, CardKind.Raid, AntEvolution.IronJaw);
    }

    private void Activate(SynergyKind synergy, CardKind skill, AntEvolution evolution)
    {
        if (_cards.Has(synergy) || !_cards.Has(skill))
        {
            return;
        }

        int antCount = 0;

        foreach (ColonyAnt ant in _crew.Ants)
        {
            antCount += ant.Evolution == evolution ? 1 : 0;
        }

        if (antCount >= Tuning.SynergyAntCount && _cards.Activate(synergy))
        {
            SynergyActivated?.Invoke(synergy);
        }
    }

    // 주기가 찼으면 참이고 다시 센다.
    private bool IsDue(CardKind kind, double periodSeconds, double seconds)
    {
        if (!_cards.Has(kind))
        {
            return false;
        }

        _elapsedByCard.TryGetValue(kind, out double elapsed);
        elapsed += seconds;
        bool isDue = elapsed >= periodSeconds;
        _elapsedByCard[kind] = isDue ? elapsed - periodSeconds : elapsed;

        return isDue;
    }

    private void AdvanceCharge(double seconds)
    {
        _chargeLeftSeconds = Math.Max(0d, _chargeLeftSeconds - seconds);

        if (IsDue(CardKind.Charge, Tuning.ChargePeriodSeconds, seconds))
        {
            _chargeLeftSeconds = Tuning.ChargeSeconds;
            _chargeTotalSeconds = Tuning.ChargeSeconds;
            Fired?.Invoke(CardKind.Charge, null);
        }
    }

    private double CalculateWalkPace()
    {
        if (!IsCharging)
        {
            return 1d;
        }

        bool isEndlessRush = _cards.Has(CardKind.EndlessMarch) && _cards.Has(SynergyKind.SugarRush);

        return isEndlessRush ? Tuning.EndlessRushSpeedRatio : Tuning.ChargeSpeedRatio;
    }

    private void OnCrewDelivered(int pieces)
    {
        if (!_cards.Has(SynergyKind.SugarRush) || _chargeLeftSeconds <= 0d)
        {
            return;
        }

        double extend = Math.Min(Tuning.RushExtendSeconds, Tuning.RushLimitSeconds - _chargeTotalSeconds);
        _chargeLeftSeconds += extend;
        _chargeTotalSeconds += extend;
    }

    private void AdvanceRaid(double seconds)
    {
        if (!IsDue(CardKind.Raid, Tuning.RaidPeriodSeconds, seconds))
        {
            return;
        }

        if (!_cards.Has(CardKind.AntRain))
        {
            Raid(FindRearLoot());
            return;
        }

        foreach (Loot loot in _table.Loots)
        {
            if (IsTarget(loot))
            {
                Raid(loot);
            }
        }
    }

    // 카드 없이도 플레이어가 누른 장물에 낙하 습격을 한 번 내린다. 뜯을 수 없는 때면 거짓이다.
    internal bool TryRaid(Loot loot)
    {
        if (loot == null || !IsTarget(loot))
        {
            return false;
        }

        Raid(loot);

        return true;
    }

    private void Raid(Loot loot)
    {
        if (loot == null)
        {
            return;
        }

        int pieces = TakeShare(loot, Tuning.RaidPieceRatio, 1);

        if (pieces == 0)
        {
            return;
        }

        Fly(_stats.CalculatePieceAmount(pieces, loot, _prices.Loots[(int)loot.Kind]), pieces);

        if (_cards.Has(SynergyKind.Crack))
        {
            CrackedLoot = loot;
            _crackLeftSeconds = Tuning.CrackSeconds;
        }

        Fired?.Invoke(CardKind.Raid, loot);
    }

    private void AdvanceShot(double seconds)
    {
        if (!IsDue(CardKind.Slingshot, Tuning.ShotPeriodSeconds, seconds))
        {
            return;
        }

        Loot loot = FindRearLoot();

        if (loot == null)
        {
            return;
        }

        int perPiece = _cards.Has(SynergyKind.StickyCrumbs) ? 2 : 1;
        int pieces = TakeShare(loot, Tuning.ShotPieceRatio, perPiece);

        if (pieces == 0)
        {
            return;
        }

        LootSpec spec = _prices.Loots[(int)loot.Kind];
        bool isCannon = _cards.Has(CardKind.GoldCannon) && !loot.IsGolden;
        decimal amount = isCannon
            ? pieces * spec.PiecePrice * Tuning.CardGoldMultiplier
            : _stats.CalculatePieceAmount(pieces, loot, spec);
        Fly(amount, pieces);
        Fired?.Invoke(CardKind.Slingshot, loot);
    }

    // 그 장물 조각 수의 비율만큼, 최소 한 개를 뗀다. 달은 마지막 한 조각을 남겨 플레이어가 든다.
    private int TakeShare(Loot loot, double ratio, int perPiece)
    {
        int share = Math.Max(1, (int)(_prices.Loots[(int)loot.Kind].Pieces * ratio)) * perPiece;
        int limit = loot.Kind == LootKind.Moon ? loot.RemainingPieces - 1 : loot.RemainingPieces;

        return loot.TakePieces(Math.Min(share, limit));
    }

    private void AdvanceTunnels(double seconds)
    {
        Tunnels.Advance(seconds);

        if (_cards.Has(CardKind.TunnelNet))
        {
            foreach (Loot loot in _table.Loots)
            {
                if (IsTarget(loot))
                {
                    Tunnels.Open(loot, double.PositiveInfinity);
                }
            }

            return;
        }

        if (!IsDue(CardKind.Tunnel, Tuning.TunnelPeriodSeconds, seconds))
        {
            return;
        }

        Loot rear = FindRearLoot();

        if (rear != null)
        {
            Tunnels.Open(rear, Tuning.TunnelSeconds);
            Fired?.Invoke(CardKind.Tunnel, rear);
        }
    }

    private void AdvanceCommand(double seconds)
    {
        _command.Advance(seconds);

        if (!IsDue(CardKind.Command, Tuning.CommandPeriodSeconds, seconds))
        {
            return;
        }

        foreach (CapoSquad squad in _command.Call(_cards.Has(CardKind.Discipline)))
        {
            Commanded?.Invoke(squad);
        }
    }

    private bool TrySendBelow(Loot loot, decimal amount, int pieces)
    {
        if (!Tunnels.TryEnter(loot))
        {
            return false;
        }

        Fly(amount, pieces);
        Fired?.Invoke(CardKind.TunnelNet, loot);
        OnCrewDelivered(pieces);

        return true;
    }

    private void OnShockBroken(Loot loot, int pieces)
    {
        Fly(_stats.CalculatePieceAmount(pieces, loot, _prices.Loots[(int)loot.Kind]), pieces);
        Fired?.Invoke(CardKind.Domino, loot);
    }

    private void Fly(decimal amount, int pieces) => _flights.Launch(amount, pieces, Tuning.FlightSeconds);

    // 개미가 뒤쪽 장물을 늦게 먹으므로 카드는 가장 뒤쪽을 고른다. 없으면 null이다.
    private Loot FindRearLoot()
    {
        Loot rear = null;

        foreach (Loot loot in _table.Loots)
        {
            if (IsTarget(loot) && (rear == null || loot.SpotIndex > rear.SpotIndex))
            {
                rear = loot;
            }
        }

        return rear;
    }

    private static bool IsTarget(Loot loot) => loot.IsReachable && loot.CanBeBitten
        && loot.RemainingPieces > 0 && !SideLoot.IsSealed(loot.Kind);
}
