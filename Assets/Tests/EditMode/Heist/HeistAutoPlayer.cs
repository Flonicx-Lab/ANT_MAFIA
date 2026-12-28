using System;
using System.Collections.Generic;
using System.Linq;

// 계산 모형의 사는 방식과 손놀림을 그대로 옮겨 새 엔진의 한 판을 끝까지 돌린다.
public class HeistAutoPlayer
{
    private const double StepSeconds = 0.1;
    private const double HandLiftDelaySeconds = 1.2;

    // 싼 부하부터다.
    public static readonly Henchman[] CheapestOrder =
    {
        Henchman.Roach, Henchman.Fly, Henchman.Mantis, Henchman.Stag
    };

    private static readonly HeistWish s_ant = new(HeistPurchase.Worker);
    private static readonly HeistWish s_soldier = new(HeistPurchase.Soldier);
    private static readonly HeistWish s_jaw = new(HeistPurchase.Jaw);
    private static readonly HeistWish s_walk = new(HeistPurchase.Walk);
    private static readonly HeistWish s_mouth = new(HeistPurchase.Mouth);
    private static readonly HeistWish s_crit = new(HeistPurchase.Crit);
    private static readonly HeistWish s_hole = new(HeistPurchase.HoleWidth);
    private static readonly HeistWish s_picker = new(HeistPurchase.Collector);
    private static readonly HeistWish s_errand = new(HeistPurchase.Errand);
    private static readonly HeistWish s_boss = new(HeistPurchase.Boss);
    private static readonly HeistWish s_honey = new(HeistPurchase.HoneyPot);
    private static readonly HeistWish s_wing = new(HeistPurchase.Winged);
    private static readonly HeistWish s_soldierTraining = new(HeistPurchase.SoldierTraining);
    private static readonly HeistWish s_wingTraining = new(HeistPurchase.WingedTraining);
    private static readonly HeistWish s_pickerTraining = new(HeistPurchase.CollectorTraining);
    private static readonly HeistWish s_honeyTraining = new(HeistPurchase.HoneyPotTraining);
    private static readonly HeistWish s_anyRule = new(ShopCategory.Rule, null, LootKind.Sugar);
    private static readonly HeistWish s_gear = new(ShopCategory.Equipment, null, LootKind.Sugar);
    private static readonly HeistWish s_mapGoods = new(ShopCategory.Map, null, LootKind.Sugar);

    private static readonly HeistWish s_promotion = default;

    private static readonly HeistWish[] s_everything =
    {
        s_ant, s_soldier, s_jaw, s_walk, s_mouth, s_crit, s_hole, s_picker, s_anyRule, s_errand, s_boss, s_honey,
        s_wing, s_gear, s_mapGoods, s_soldierTraining, s_wingTraining, s_pickerTraining, s_honeyTraining
    };

    private readonly HeistPriceTable _prices;
    private readonly HeistManager _heist;
    private readonly HeistPlayStyle _style;
    private readonly List<(int StageIndex, string Bottleneck)> _moments = new();
    private readonly List<(int Moment, string Choice, decimal Cost)> _purchases = new();
    private readonly List<(int Moment, LootKind? Loot, decimal Cost)> _openings = new();
    private readonly List<decimal> _earnings = new();
    private readonly List<(int Moment, Henchman Henchman)> _hires = new();
    private decimal _earned;
    private int _roachRunCount;
    private (int, LootKind, int, int) _lastHappening;
    private double _dullSeconds;

    // 0.1초마다 어느 구역에서 무엇이 가장 막혔는지다.
    public IReadOnlyList<(int StageIndex, string Bottleneck)> Moments => _moments;

    // 무엇을 몇 번째 순간에 얼마에 샀는지다.
    public IReadOnlyList<(int Moment, string Choice, decimal Cost)> Purchases => _purchases;

    // 장물을 열거나 상납금을 낸 순간이다. 상납금이면 장물이 null이다.
    public IReadOnlyList<(int Moment, LootKind? Loot, decimal Cost)> Openings => _openings;

    // 살 것도, 새로 벌어지는 일도 없던 가장 긴 시간이다.
    public double LongestDullSeconds { get; private set; }

    // 그 시간이 끝난 순간이다.
    public int LongestDullMoment { get; private set; }

    // 켜면 상납금을 내지 않고 이길 때까지 모아 총공격만 한다.
    public bool NeverPaysOwner { get; set; }

    // 달 부하를 사는 차례다. 비우면 하나도 사지 않는다.
    public IReadOnlyList<Henchman> HireOrder { get; set; } = CheapestOrder;

    // 지금 손에 있는 돈이다.
    public decimal HeldMoney => _heist.Money.Balance.Amount;

    // 달 부하를 산 순간이다.
    public IReadOnlyList<(int Moment, Henchman Henchman)> Hires => _hires;

    // 사기 전에 부른다. 그 순간의 판을 떠 두는 데 쓴다.
    public event Action<HeistManager> Shopping;

    public HeistAutoPlayer(HeistPriceTable prices, HeistManager heist, HeistPlayStyle style)
    {
        _prices = prices;
        _heist = heist;
        _style = style;
    }

    // 달을 판 시각을 초로 돌려준다. 시간 안에 못 팔면 null이다.
    public double? Play(double limitSeconds)
    {
        for (int step = 1; step * StepSeconds <= limitSeconds; step++)
        {
            PickCard();
            HireStaff();
            UseSideLoots();
            PlaceByHand();
            _heist.Advance(StepSeconds);

            if (_heist.IsFinished)
            {
                return step * StepSeconds;
            }

            decimal held = _heist.Money.Balance.Amount;
            _heist.Money.CollectByCollector(_heist.Money.CollectorAllowance);
            CollectByHand();
            CollectByRoach();
            _heist.Money.EmptySafe();
            _earned += _heist.Money.Balance.Amount - held;
            _earnings.Add(_earned);
            LiftByHand();
            _moments.Add((_heist.Zone.StageIndex, FindBottleneck()));
            Shopping?.Invoke(_heist);
            Shop();
            MeasureDullness();
        }

        return null;
    }

    // 그 순간 앞의 seconds 동안 1초에 손에 들어온 돈이다.
    public decimal MeasureIncome(int moment, double seconds)
    {
        int last = Math.Min(moment, _earnings.Count) - 1;
        int first = Math.Max(0, last - (int)(seconds / StepSeconds));

        return last <= first ? 0m : (_earnings[last] - _earnings[first]) / ((last - first) * (decimal)StepSeconds);
    }

    // 아무것도 사지 않고 손으로 놓고 줍기만 하며, 그동안 손에 들어온 돈을 돌려준다.
    public decimal Work(double seconds)
    {
        decimal start = _heist.Money.Balance.Amount;
        decimal spent = 0m;

        for (int step = 0; step * StepSeconds < seconds && !_heist.IsFinished; step++)
        {
            PickCard();
            decimal before = _heist.Money.Balance.Amount;
            PlaceByHand();
            _heist.Advance(StepSeconds); // 심부름꾼도 여기서 돈을 내고 놓는다
            spent += before - _heist.Money.Balance.Amount;
            _heist.Money.CollectByCollector(_heist.Money.CollectorAllowance);
            CollectByHand();
        }

        return _heist.Money.Balance.Amount - start + spent;
    }

    // 진화, 시너지 짝, 아무 카드 순으로 고른다.
    private void PickCard()
    {
        CardDeck deck = _heist.Card.Deck;

        while (deck.IsChoosing)
        {
            RerollCard(deck);
            deck.Pick(deck.Offer.OrderBy(RankCard).First());
        }
    }

    // 밑장 빼기를 샀고 진화도 짝도 없으면 한 번 다시 뽑는다.
    private void RerollCard(CardDeck deck)
    {
        bool canReroll = !deck.IsRerollUsed && _heist.Shop.Market.GetCount(ShopItem.BottomDeal) > 0;

        if (canReroll && deck.Offer.All(kind => RankCard(kind) > 1))
        {
            deck.Reroll();
        }
    }

    private int RankCard(CardKind kind)
    {
        if (CardDeck.IsActive(kind))
        {
            return 3;
        }

        if (CardDeck.IsEvolution(kind))
        {
            return 0;
        }

        if (kind > CardKind.Might)
        {
            return 2;
        }

        CardKind pair = (int)kind < 6 ? kind + 6 : kind - 6;

        return _heist.Card.Loadout.Has(pair) ? 1 : 2;
    }

    private void HireStaff()
    {
        if (_style != HeistPlayStyle.KeepsFilling)
        {
            return;
        }

        _heist.Shop.Buy(HeistPurchase.Boss);
        _heist.Shop.Buy(HeistPurchase.Errand);

        if (_heist.Loot.UnlockedLoot >= LootKind.Watermelon)
        {
            _heist.Loot.SelectErrandLoot(LootKind.Watermelon);
        }
    }

    private void UseSideLoots()
    {
        if (_style != HeistPlayStyle.UsesSideLoots)
        {
            return;
        }

        foreach (LootKind kind in SideLoot.Kinds)
        {
            _ = _heist.Loot.IsLootOpen(kind) ? _heist.Loot.PlaceLoot(kind) : _heist.Loot.OpenSideLoot(kind);
        }
    }

    private void PlaceByHand()
    {
        int spots = _heist.Loot.Loots.Where(loot => loot.CanBeBitten)
            .Sum(loot => _prices.Loots[(int)loot.Kind].BiteSpots);

        bool hasEnoughSpots = _style != HeistPlayStyle.KeepsFilling
            && spots > 0 && spots >= _heist.Ant.Ants.Count * 0.9;

        if (_heist.Loot.FreeCells <= 0 || hasEnoughSpots)
        {
            return;
        }

        for (int i = Math.Min((int)_heist.Loot.UnlockedLoot, (int)LootKind.Car); i >= 0; i--)
        {
            if (_heist.Loot.PlaceLoot((LootKind)i) == HeistFailure.None)
            {
                return;
            }
        }
    }

    private void CollectByHand()
    {
        decimal perSecond = (7.2m * _heist.Money.ReferenceAmount) + (_heist.Money.GroundMoney.Amount * 0.03m);

        _heist.Money.Collect(perSecond * (decimal)StepSeconds);
    }

    // 화면의 바퀴벌레처럼 한 번 달릴 때 누운 돈을 다 쓸어 온다.
    private void CollectByRoach()
    {
        int runCount = _heist.Shop.Henchmen.FindJob(Henchman.Roach)?.StrikeCount ?? 0;

        if (runCount > _roachRunCount)
        {
            _heist.Money.Collect(_heist.Money.GroundMoney.Amount);
        }

        _roachRunCount = runCount;
    }

    private void LiftByHand()
    {
        foreach (Loot loot in _heist.Loot.Loots.ToList())
        {
            if (loot.LiftableSeconds < HandLiftDelaySeconds)
            {
                continue;
            }

            if (loot.Kind == LootKind.Moon)
            {
                _heist.Lift.LiftMoon();
            }
            else if (!loot.IsMarked)
            {
                _heist.Lift.Steal(loot);
            }
        }
    }

    private void Shop()
    {
        decimal? goal = FindGoal(out bool isStageGoal);

        bool attacks = NeverPaysOwner || _style == HeistPlayStyle.Attacks;
        bool canWin = attacks && isStageGoal && _heist.Zone.War.Odds == FightOdds.Winning;

        if (canWin && _heist.Zone.AttackOwner() == HeistFailure.None)
        {
            return;
        }

        if (NeverPaysOwner && isStageGoal)
        {
            goal = null;
        }

        // 달은 굴을 다 넓혀야 열려, 그때까지는 굴 값을 모은다.
        if (!isStageGoal && goal.HasValue && _heist.Loot.NeedsWiderHole(_heist.Loot.UnlockedLoot + 1))
        {
            goal = GetCost(s_hole);

            if (_heist.Money.Balance.Amount >= goal.Value)
            {
                _purchases.Add((_moments.Count, Name(s_hole), goal.Value));
                Buy(s_hole);
                return;
            }
        }

        if (goal.HasValue && _heist.Money.Balance.Amount >= goal.Value)
        {
            _openings.Add((_moments.Count, isStageGoal ? null : _heist.Loot.UnlockedLoot + 1, goal.Value));
            _ = isStageGoal ? _heist.Zone.ExpandStage() : _heist.Loot.UnlockNextLoot();
            return;
        }

        if (SavesForHenchman())
        {
            return;
        }

        string bottleneck = FindBottleneck();

        HeistWish? wish = Choose(bottleneck);
        bool isSaving = goal.HasValue && _heist.Money.Balance.Amount > goal.Value * 0.6m;

        if (wish == null || isSaving)
        {
            return;
        }

        int lootIndex = Math.Min((int)_heist.Loot.UnlockedLoot, (int)LootKind.Car);
        bool isMoonJammed = _heist.Loot.Loots.Any(loot => loot.Kind == LootKind.Moon && loot.IsJammed);
        decimal reserve = bottleneck == "자리" || isMoonJammed ? 0m : _prices.Loots[lootIndex].PlaceCost * 0.5m;

        if (_heist.Money.Balance.Amount >= GetCost(wish.Value) + reserve)
        {
            _purchases.Add((_moments.Count, Name(wish.Value), GetCost(wish.Value)));
            Buy(wish.Value);
        }
    }

    // 달을 연 뒤에는 정한 차례로 부하를 산다. 살 만큼 모이는 중이면 다른 것을 사지 않는다.
    private bool SavesForHenchman()
    {
        Henchman[] offers = HireOrder
            .Where(henchman => _heist.Shop.Henchmen.CheckHire(henchman) == HeistFailure.None).ToArray();

        if (offers.Length == 0)
        {
            return false;
        }

        if (_heist.Shop.Hire(offers[0]) == HeistFailure.None)
        {
            _hires.Add((_moments.Count, offers[0]));
        }

        return true;
    }

    // 구매, 카드, 구역과 장물 열기, 주인과의 싸움을 벌어지는 일로 친다.
    private void MeasureDullness()
    {
        var happening = (_heist.Zone.StageIndex, _heist.Loot.UnlockedLoot, _heist.Card.Deck.PickCount,
            _purchases.Count + _hires.Count);
        bool isBusy = happening != _lastHappening || _heist.Zone.War.IsFighting || CanAffordAnything();
        _lastHappening = happening;
        _dullSeconds = isBusy ? 0d : _dullSeconds + StepSeconds;

        if (_dullSeconds > LongestDullSeconds)
        {
            LongestDullSeconds = _dullSeconds;
            LongestDullMoment = _moments.Count;
        }
    }

    private bool CanAffordAnything()
    {
        return s_everything.Any(wish => IsOffered(wish) && _heist.Money.Balance.Amount >= GetCost(wish));
    }

    private decimal? FindGoal(out bool isStageGoal)
    {
        isStageGoal = (int)_heist.Loot.UnlockedLoot == _heist.Zone.StageIndex;

        if (_heist.Loot.UnlockedLoot == LootKind.Moon)
        {
            return null;
        }

        return isStageGoal
            ? _heist.Zone.Toll.Amount
            : _prices.Loots[(int)_heist.Loot.UnlockedLoot + 1].OpenCost;
    }

    private string FindBottleneck()
    {
        int count = _heist.Ant.Ants.Count;

        if (_heist.Loot.Loots.Any(loot => loot.IsJammed))
        {
            return "들기";
        }

        if (_heist.Money.GroundMoney.Amount > _heist.Money.ReferenceAmount * 25m)
        {
            return "줍기";
        }

        if (CountAnts(AntState.Queuing) > 1 + (count * 0.2))
        {
            return "구멍";
        }

        if (CountAnts(AntState.Waiting) > count * 0.25)
        {
            return "자리";
        }

        bool isBiting = CountAnts(AntState.Biting)
            >= CountAnts(AntState.Returning) + CountAnts(AntState.Carrying);

        return isBiting ? "깨물기" : "걷기";
    }

    private int CountAnts(AntState state) => _heist.Ant.Ants.Count(ant => ant.State == state);

    private HeistWish? Choose(string bottleneck)
    {
        if (_style == HeistPlayStyle.Cheapest)
        {
            return Cheapest(s_everything);
        }

        if (_style == HeistPlayStyle.AntsOnly)
        {
            return Cheapest(s_ant, s_soldier);
        }

        if (_style == HeistPlayStyle.Misfits)
        {
            // 걸린 장물은 넓히는 것 말고 풀 길이 없어 그것만은 산다.
            return bottleneck == "들기"
                ? Cheapest(ListCures(bottleneck))
                : Cheapest(s_everything.Except(ListCures(bottleneck)).ToArray());
        }

        HeistWish[] cures = ListCures(bottleneck);
        bool canPromote = _style == HeistPlayStyle.Promotes && bottleneck is "깨물기" or "걷기";
        HeistWish? wish = Cheapest(canPromote ? cures.Append(s_promotion).ToArray() : cures);

        if (wish != null)
        {
            return wish;
        }

        return bottleneck == "자리"
            ? Cheapest(s_jaw, s_mouth, s_anyRule)
            : Cheapest(s_ant, s_soldier, s_wing, s_mouth, s_anyRule, s_errand, s_boss, s_gear, s_mapGoods,
                s_soldierTraining, s_wingTraining);
    }

    private static HeistWish[] ListCures(string bottleneck)
    {
        return bottleneck switch
        {
            "깨물기" => new[] { s_jaw, s_crit, s_mouth, s_soldier, s_soldierTraining, s_gear },
            "걷기" => new[] { s_walk, s_mapGoods, s_wing, s_wingTraining, s_gear },
            "구멍" => new[] { s_honey, s_honeyTraining, s_gear },
            "줍기" => new[] { s_picker, s_pickerTraining },
            "자리" => new[] { s_errand },
            "들기" => new[] { s_hole },
            _ => Array.Empty<HeistWish>()
        };
    }

    private HeistWish? Cheapest(params HeistWish[] wishes)
    {
        List<HeistWish> offered = wishes.Where(IsOffered).ToList();

        return offered.Count == 0 ? null : offered.OrderBy(GetCost).First();
    }

    private bool IsOffered(HeistWish wish)
    {
        if (wish.Purchase.HasValue)
        {
            return _heist.Shop.Levels.CheckOffer(wish.Purchase.Value, _heist.Zone.StageIndex) == HeistFailure.None;
        }

        if (!wish.Category.HasValue)
        {
            return _heist.Shop.Capos.CheckOffer() == HeistFailure.None;
        }

        ShopItem? offer = _heist.Shop.Market.FindOffer(wish.Category.Value);

        return offer.HasValue && _heist.Loot.UnlockedLoot >= wish.EarliestLoot
            && (!wish.Item.HasValue || wish.Item == offer);
    }

    private decimal GetCost(HeistWish wish)
    {
        if (wish.Purchase.HasValue)
        {
            return _heist.Shop.GetCost(wish.Purchase.Value).Amount;
        }

        return wish.Category.HasValue
            ? _heist.Shop.Market.GetCost(wish.Category.Value).Amount
            : _heist.Shop.Capos.Cost.Amount;
    }

    private string Name(HeistWish wish)
    {
        if (wish.Purchase.HasValue)
        {
            return wish.Purchase.ToString();
        }

        return wish.Category.HasValue ? _heist.Shop.Market.FindOffer(wish.Category.Value).ToString() : "Promotion";
    }

    private void Buy(HeistWish wish)
    {
        if (wish.Purchase.HasValue)
        {
            _heist.Shop.Buy(wish.Purchase.Value);
            return;
        }

        _ = wish.Category.HasValue ? _heist.Shop.BuyShopItem(wish.Category.Value) : _heist.Shop.PromoteCapo();
    }
}
