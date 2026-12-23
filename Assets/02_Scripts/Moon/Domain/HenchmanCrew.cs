using System;
using System.Collections.Generic;
using System.Linq;

// 달 구역에서 산 옛 주인들이 달을 뜯고 떠받치는 일을 진행한다. 돈은 조각이 구멍에 닿은 뒤에 바닥에 떨어진다.
public class HenchmanCrew
{
    public const double FlyFlightSeconds = 1d; // 파리가 조각을 물고 구멍까지 나는 시간이다
    public const double ChunkFlightSeconds = 0.8d; // 사마귀가 베어 낸 덩어리가 구멍까지 가는 시간이다

    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly LootTable _table;
    private readonly LiftYard _lifts;
    private readonly HeistCards _cards;
    private readonly CardFlights _flights = new();
    private readonly List<Henchman> _hired = new();
    private readonly Dictionary<Henchman, HenchmanJob> _jobsByHenchman = new();
    private decimal _searchedAmount; // 바퀴벌레가 이미 뒤진 만큼이다. 이 뒤로 떨어진 돈에서 새로 찾아낸다

    // 산 순서다.
    public IReadOnlyList<Henchman> Hired => _hired;

    public decimal FlyingAmount => _flights.FlyingAmount;

    private Loot Moon => _table.Find(LootKind.Moon);

    private HenchmanTuning Tuning => _prices.Henchmen;

    // 파리가 떼거나, 낫이 박히거나, 바퀴벌레가 달리기 시작하거나, 뿔이 닿은 순간이다.
    public event Action<Henchman> Struck;

    // 조각이 구멍에 닿아 바닥 돈이 된 값이다.
    public event Action<decimal> Delivered;

    // 바퀴벌레가 찾아내 바닥 돈이 된 값이다.
    public event Action<decimal> Found;

    public HenchmanCrew(HeistPriceTable prices, CrewStats stats, LootTable table, LiftYard lifts, HeistCards cards)
    {
        _prices = prices;
        _stats = stats;
        _table = table;
        _lifts = lifts;
        _cards = cards;
    }

    // 사지 않았으면 null이다.
    public HenchmanJob FindJob(Henchman henchman) => _jobsByHenchman.GetValueOrDefault(henchman);

    public Money GetCost(Henchman henchman) => new(Tuning.GetCost(henchman));

    // 달이 놓인 뒤부터 들기 전까지 판다. 들거나 구멍에 걸린 뒤에는 할 일이 없다.
    public HeistFailure CheckHire(Henchman henchman)
    {
        if (_jobsByHenchman.ContainsKey(henchman))
        {
            return HeistFailure.MaxReached;
        }

        Loot moon = Moon;

        return moon == null || moon.IsBeingLifted || moon.IsJammed ? HeistFailure.NotUnlocked : HeistFailure.None;
    }

    internal HeistFailure Buy(Henchman henchman, HeistPurse purse)
    {
        HeistFailure failure = CheckHire(henchman);

        if (failure == HeistFailure.None && !purse.TryPay(GetCost(henchman)))
        {
            failure = HeistFailure.NotEnoughMoney;
        }

        if (failure == HeistFailure.None)
        {
            Add(henchman);
            _searchedAmount = henchman == Henchman.Roach ? purse.DroppedAmount : _searchedAmount;
        }

        return failure;
    }

    // 떠받치던 달은 이어 열어도 그만큼 가볍다.
    internal void Restore(IReadOnlyList<Henchman> hired)
    {
        foreach (Henchman henchman in (hired ?? Array.Empty<Henchman>()).Distinct())
        {
            Add(henchman);
            FindJob(henchman).SkipArrival();
        }

        if (_hired.Contains(Henchman.Stag))
        {
            _lifts.MoonRevealRatio = Math.Max(_lifts.MoonRevealRatio, Tuning.StagLiftRatioLimit);
        }
    }

    internal void Advance(double seconds, HeistPurse purse)
    {
        Deliver(_flights.Advance(seconds));
        Loot moon = Moon;
        bool hasWork = moon != null && moon.IsReachable && moon.CanBeBitten;

        foreach (Henchman henchman in _hired)
        {
            if (_jobsByHenchman[henchman].Advance(seconds, hasWork))
            {
                Strike(henchman, moon, purse);
            }
        }
    }

    // 판이 끝날 때 나르던 조각을 모두 내려놓는다.
    internal void Land() => Deliver(_flights.Advance(double.MaxValue));

    private void Add(Henchman henchman)
    {
        _hired.Add(henchman);
        _jobsByHenchman.Add(henchman, CreateJob(henchman));
    }

    private HenchmanJob CreateJob(Henchman henchman)
    {
        double periodSeconds = Tuning.GetPeriodSeconds(henchman);

        return henchman switch
        {
            Henchman.Fly => new HenchmanJob(periodSeconds, 0.5d, 1.2d),
            Henchman.Mantis => new HenchmanJob(periodSeconds, 0.9d, 2.2d),
            Henchman.Roach => new HenchmanJob(periodSeconds, 0.3d, 1.2d),
            _ => new HenchmanJob(periodSeconds, 1d, 2.4d)
        };
    }

    private void Strike(Henchman henchman, Loot moon, HeistPurse purse)
    {
        switch (henchman)
        {
            case Henchman.Fly:
                Tear(moon, Tuning.FlyPieceRatio, FlyFlightSeconds);
                break;
            case Henchman.Mantis:
                Tear(moon, Tuning.MantisPieceRatio, ChunkFlightSeconds);
                break;
            case Henchman.Roach:
                FindMoney(purse);
                break;
            case Henchman.Stag:
                double raised = Math.Min(Tuning.StagLiftRatioLimit, _lifts.MoonRevealRatio + Tuning.StagLiftRatioPerPush);
                _lifts.MoonRevealRatio = Math.Max(_lifts.MoonRevealRatio, raised);
                break;
        }

        Struck?.Invoke(henchman);
    }

    // 찾아낸 돈에서는 다시 찾지 않는다.
    private void FindMoney(HeistPurse purse)
    {
        decimal found = (purse.DroppedAmount - _searchedAmount) * (decimal)Tuning.RoachFindRatio;
        purse.DropToGround(new Money(found));
        _searchedAmount = purse.DroppedAmount;
        Found?.Invoke(found);
    }

    // 달은 마지막 한 조각을 남겨 플레이어가 든다.
    private void Tear(Loot moon, double ratio, double flightSeconds)
    {
        LootSpec spec = _prices.Loots[(int)LootKind.Moon];
        int pieces = moon.TakePieces(Math.Min((int)(spec.Pieces * ratio), moon.RemainingPieces - 1));
        _flights.Launch(_stats.CalculatePieceAmount(pieces, moon, spec), pieces, flightSeconds);
    }

    private void Deliver((decimal Amount, int Pieces) arrived)
    {
        if (arrived.Pieces == 0)
        {
            return;
        }

        decimal paid = _cards.Drop(arrived.Amount);
        _cards.Deck.CountPieces(arrived.Pieces);
        Delivered?.Invoke(paid);
    }
}
