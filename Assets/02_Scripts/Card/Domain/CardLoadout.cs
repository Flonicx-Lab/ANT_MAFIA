using System.Collections.Generic;

// 지금 켜진 카드와 시너지, 그것이 바꾸는 개미의 수치다. 무엇을 언제 켜는지는 고르는 쪽이 정한다.
public class CardLoadout
{
    private const int CardsPerGroup = 6;

    private readonly List<CardKind> _cards = new(); // 얻은 순서가 칸의 순서다
    private readonly HashSet<SynergyKind> _synergies = new();

    public HeistTuning Tuning { get; }

    // 총공격이 달려드는 장물이다. 없으면 null이다.
    public Loot RushLoot { get; private set; }

    // 구멍에 들어가는 돈의 배수다. 웃돈 거래가 바꾼다.
    public decimal PriceRatio { get; private set; } = 1m;

    public IReadOnlyCollection<CardKind> Cards => _cards;
    public IReadOnlyCollection<SynergyKind> Synergies => _synergies;

    // 걷는 시간과 깨무는 시간이 평소의 몇 배로 흐르는지다. 돌격과 금 간 자리가 바꾼다.
    public double WalkPace { get; private set; } = 1d;
    public double BitePace { get; private set; } = 1d;

    public double WalkSpeedRatio => Has(CardKind.Overtime) ? Tuning.OvertimeSpeedRatio : 1d;
    public double BiteTimeRatio => Has(CardKind.Jaws) ? Tuning.JawsBiteTimeRatio : 1d;
    public double LiftStrengthRatio => Has(CardKind.Might) ? Tuning.MightLiftRatio : 1d;
    public double HoleBonusPerSecond => Has(CardKind.Shovel) ? Tuning.ShovelPerSecond : 0d;
    public decimal FightStrengthRatio => Has(CardKind.Loyalty) ? Tuning.LoyaltyFightRatio : 1m;
    public double RecoveryTimeRatio => Has(CardKind.FirstAid) ? Tuning.FirstAidTimeRatio : 1d;
    public decimal TollRatio => Has(CardKind.BackDeal) ? Tuning.BackDealTollRatio : 1m;

    public CardLoadout(HeistTuning tuning)
    {
        Tuning = tuning;
    }

    // 진화한 스킬은 원래 스킬로도 친다. 그래서 스킬의 시너지가 남는다.
    public bool Has(CardKind kind)
    {
        bool hasEvolution = (int)kind < CardsPerGroup && _cards.Contains(kind + (CardsPerGroup * 2));

        return hasEvolution || _cards.Contains(kind);
    }

    public bool Has(SynergyKind kind) => _synergies.Contains(kind);

    internal void Add(CardKind kind)
    {
        if (!_cards.Contains(kind))
        {
            _cards.Add(kind);
        }
    }

    // 처음 켜질 때만 참이다.
    public bool Activate(SynergyKind kind) => _synergies.Add(kind);

    internal void SetRush(Loot loot) => RushLoot = loot;

    internal void SetPriceRatio(decimal ratio) => PriceRatio = ratio;

    internal void SetPace(double walkPace, double bitePace)
    {
        WalkPace = walkPace;
        BitePace = bitePace;
    }
}
