using System;
using System.Collections.Generic;
using System.Linq;

// 계산 모형의 사는 방식과 손놀림을 그대로 옮겨 새 엔진의 한 판을 끝까지 돌린다.
public class HeistAutoPlayer
{
    private const double StepSeconds = 0.1;
    private const double HandLiftDelaySeconds = 1.2;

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
    private static readonly HeistWish s_anyRule = new(ShopCategory.Rule, null, LootKind.Sugar);
    private static readonly HeistWish s_gear = new(ShopCategory.Equipment, null, LootKind.Sugar);
    private static readonly HeistWish s_mapGoods = new(ShopCategory.Map, null, LootKind.Sugar);

    private static readonly HeistWish[] s_everything =
    {
        s_ant, s_soldier, s_jaw, s_walk, s_mouth, s_crit, s_hole, s_picker, s_anyRule, s_errand, s_boss, s_honey,
        s_wing, s_gear, s_mapGoods
    };

    private readonly HeistPriceTable _prices;
    private readonly HeistGame _game;
    private readonly HeistPlayStyle _style;
    private readonly List<(int StageIndex, string Bottleneck)> _moments = new();
    private readonly List<(int Moment, string Choice)> _purchases = new();
    private (int, LootKind, int, int) _lastHappening;
    private double _dullSeconds;

    // 0.1초마다 어느 구역에서 무엇이 가장 막혔는지다.
    public IReadOnlyList<(int StageIndex, string Bottleneck)> Moments => _moments;

    // 무엇을 몇 번째 순간에 샀는지다.
    public IReadOnlyList<(int Moment, string Choice)> Purchases => _purchases;

    // 살 것도, 새로 벌어지는 일도 없던 가장 긴 시간이다.
    public double LongestDullSeconds { get; private set; }

    // 켜면 상납금을 내지 않고 이길 때까지 모아 총공격만 한다.
    public bool NeverPaysOwner { get; set; }

    // 사기 전에 부른다. 그 순간의 판을 떠 두는 데 쓴다.
    public event Action<HeistGame> Shopping;

    public HeistAutoPlayer(HeistPriceTable prices, HeistGame game, HeistPlayStyle style)
    {
        _prices = prices;
        _game = game;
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
            _game.Advance(StepSeconds);

            if (_game.IsFinished)
            {
                return step * StepSeconds;
            }

            _game.CollectByCollector(_game.CollectorAllowance);
            CollectByHand();
            _game.EmptySafe();
            LiftByHand();
            _moments.Add((_game.StageIndex, FindBottleneck()));
            Shopping?.Invoke(_game);
            Shop();
            MeasureDullness();
        }

        return null;
    }

    // 아무것도 사지 않고 손으로 놓고 줍기만 하며, 그동안 손에 들어온 돈을 돌려준다.
    public decimal Work(double seconds)
    {
        decimal start = _game.Balance.Amount;
        decimal spent = 0m;

        for (int step = 0; step * StepSeconds < seconds && !_game.IsFinished; step++)
        {
            PickCard();
            decimal before = _game.Balance.Amount;
            PlaceByHand();
            _game.Advance(StepSeconds); // 심부름꾼도 여기서 돈을 내고 놓는다
            spent += before - _game.Balance.Amount;
            _game.CollectByCollector(_game.CollectorAllowance);
            CollectByHand();
        }

        return _game.Balance.Amount - start + spent;
    }

    // 진화, 시너지 짝, 아무 카드 순으로 고른다.
    private void PickCard()
    {
        CardDeck deck = _game.Cards.Deck;

        while (deck.IsChoosing)
        {
            RerollCard(deck);
            deck.Pick(deck.Offer.OrderBy(RankCard).First());
        }
    }

    // 밑장 빼기를 샀고 진화도 짝도 없으면 한 번 다시 뽑는다.
    private void RerollCard(CardDeck deck)
    {
        bool canReroll = !deck.IsRerollUsed && _game.Market.GetCount(ShopItem.BottomDeal) > 0;

        if (canReroll && deck.Offer.All(kind => RankCard(kind) > 1))
        {
            deck.Reroll();
        }
    }

    private int RankCard(CardKind kind)
    {
        if (kind >= CardKind.AllOut)
        {
            return 3;
        }

        if (kind >= CardKind.EndlessMarch)
        {
            return 0;
        }

        CardKind pair = (int)kind < 6 ? kind + 6 : kind - 6;

        return _game.Cards.Loadout.Has(pair) ? 1 : 2;
    }

    private void HireStaff()
    {
        if (_style != HeistPlayStyle.KeepsFilling)
        {
            return;
        }

        _game.Buy(HeistPurchase.Boss);
        _game.Buy(HeistPurchase.Errand);

        if (_game.UnlockedLoot >= LootKind.Watermelon)
        {
            _game.SelectErrandLoot(LootKind.Watermelon);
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
            _ = _game.IsLootOpen(kind) ? _game.PlaceLoot(kind) : _game.OpenSideLoot(kind);
        }
    }

    private void PlaceByHand()
    {
        int spots = _game.Loots.Sum(loot => _prices.Loots[(int)loot.Kind].BiteSpots);

        bool hasEnoughSpots = _style != HeistPlayStyle.KeepsFilling
            && _game.Loots.Count > 0 && spots >= _game.Ants.Count * 0.9;

        if (_game.FreeCells <= 0 || hasEnoughSpots)
        {
            return;
        }

        for (int i = Math.Min((int)_game.UnlockedLoot, (int)LootKind.Car); i >= 0; i--)
        {
            if (_game.PlaceLoot((LootKind)i) == HeistFailure.None)
            {
                return;
            }
        }
    }

    private void CollectByHand()
    {
        decimal perSecond = (7.2m * _game.ReferenceAmount) + (_game.GroundMoney.Amount * 0.03m);

        _game.Collect(perSecond * (decimal)StepSeconds);
    }

    private void LiftByHand()
    {
        foreach (Loot loot in _game.Loots.ToList())
        {
            if (loot.LiftableSeconds < HandLiftDelaySeconds)
            {
                continue;
            }

            if (loot.Kind == LootKind.Moon)
            {
                _game.LiftMoon();
            }
            else if (!loot.IsMarked)
            {
                _game.Steal(loot);
            }
        }
    }

    private void Shop()
    {
        decimal? goal = FindGoal(out bool isStageGoal);

        bool attacks = NeverPaysOwner || _style == HeistPlayStyle.Attacks;
        bool canWin = attacks && isStageGoal && _game.War.Odds == FightOdds.Winning;

        if (canWin && _game.AttackOwner() == HeistFailure.None)
        {
            return;
        }

        if (NeverPaysOwner && isStageGoal)
        {
            goal = null;
        }

        if (goal.HasValue && _game.Balance.Amount >= goal.Value)
        {
            _ = isStageGoal ? _game.ExpandStage() : _game.UnlockNextLoot();
            return;
        }

        string bottleneck = FindBottleneck();

        if (_style == HeistPlayStyle.Merges && bottleneck == "구멍" && _game.MergeCapo() == HeistFailure.None)
        {
            return;
        }

        HeistWish? wish = Choose(bottleneck);
        bool isSaving = goal.HasValue && _game.Balance.Amount > goal.Value * 0.6m;

        if (wish == null || isSaving)
        {
            return;
        }

        int lootIndex = Math.Min((int)_game.UnlockedLoot, (int)LootKind.Car);
        decimal reserve = bottleneck == "자리" ? 0m : _prices.Loots[lootIndex].PlaceCost * 0.5m;

        if (_game.Balance.Amount >= GetCost(wish.Value) + reserve)
        {
            _purchases.Add((_moments.Count, Name(wish.Value)));
            Buy(wish.Value);
        }
    }

    // 구매, 카드, 구역과 장물 열기, 주인과의 싸움을 벌어지는 일로 친다.
    private void MeasureDullness()
    {
        var happening = (_game.StageIndex, _game.UnlockedLoot, _game.Cards.Deck.PickCount, _purchases.Count);
        bool isBusy = happening != _lastHappening || _game.War.IsFighting || CanAffordAnything();
        _lastHappening = happening;
        _dullSeconds = isBusy ? 0d : _dullSeconds + StepSeconds;
        LongestDullSeconds = Math.Max(LongestDullSeconds, _dullSeconds);
    }

    private bool CanAffordAnything()
    {
        return s_everything.Any(wish => IsOffered(wish) && _game.Balance.Amount >= GetCost(wish));
    }

    private decimal? FindGoal(out bool isStageGoal)
    {
        isStageGoal = (int)_game.UnlockedLoot == _game.StageIndex;

        if (_game.UnlockedLoot == LootKind.Moon)
        {
            return null;
        }

        return isStageGoal
            ? _prices.Stages[_game.StageIndex + 1].ExpandCost
            : _prices.Loots[(int)_game.UnlockedLoot + 1].OpenCost;
    }

    private string FindBottleneck()
    {
        int count = _game.Ants.Count;

        if (_game.GroundMoney.Amount > _game.ReferenceAmount * 25m)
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

    private int CountAnts(AntState state) => _game.Ants.Count(ant => ant.State == state);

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
            return Cheapest(s_everything.Except(ListCures(bottleneck)).ToArray());
        }

        HeistWish? wish = Cheapest(ListCures(bottleneck));

        if (wish != null)
        {
            return wish;
        }

        return bottleneck == "자리"
            ? Cheapest(s_jaw, s_mouth, s_anyRule)
            : Cheapest(s_ant, s_soldier, s_wing, s_mouth, s_anyRule, s_errand, s_boss, s_gear, s_mapGoods);
    }

    private static HeistWish[] ListCures(string bottleneck)
    {
        return bottleneck switch
        {
            "깨물기" => new[] { s_jaw, s_crit, s_mouth, s_soldier, s_gear },
            "걷기" => new[] { s_walk, s_mapGoods, s_wing, s_gear },
            "구멍" => new[] { s_hole, s_honey },
            "줍기" => new[] { s_picker },
            "자리" => new[] { s_errand },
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
            return _game.Levels.CheckOffer(wish.Purchase.Value, _game.StageIndex) == HeistFailure.None;
        }

        ShopItem? offer = _game.Market.FindOffer(wish.Category.Value);

        return offer.HasValue && _game.UnlockedLoot >= wish.EarliestLoot
            && (!wish.Item.HasValue || wish.Item == offer);
    }

    private decimal GetCost(HeistWish wish)
    {
        return wish.Purchase.HasValue
            ? _game.Levels.GetCost(wish.Purchase.Value).Amount
            : _game.Market.GetCost(wish.Category.Value).Amount;
    }

    private string Name(HeistWish wish)
    {
        return wish.Purchase?.ToString() ?? _game.Market.FindOffer(wish.Category.Value).ToString();
    }

    private void Buy(HeistWish wish)
    {
        _ = wish.Purchase.HasValue ? _game.Buy(wish.Purchase.Value) : _game.BuyShopItem(wish.Category.Value);
    }
}
