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
    private static readonly HeistWish s_deal = new(ShopCategory.Rule, ShopItem.Bargain, LootKind.Watermelon);
    private static readonly HeistWish s_anyRule = new(ShopCategory.Rule, null, LootKind.Sugar);
    private static readonly HeistWish s_bag = new(ShopCategory.Equipment, ShopItem.LeatherBag, LootKind.Donut);
    private static readonly HeistWish s_road = new(ShopCategory.Map, ShopItem.HoneyRoad, LootKind.Watermelon);
    private static readonly HeistWish s_hole2 = new(ShopCategory.Map, ShopItem.SecondHole, LootKind.Car);

    private readonly HeistPriceTable _prices;
    private readonly HeistGame _game;
    private readonly HeistPlayStyle _style;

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
            Shop();
        }

        return null;
    }

    // 진화, 시너지 짝, 아무 카드 순으로 고른다.
    private void PickCard()
    {
        CardDeck deck = _game.Cards.Deck;

        while (deck.IsChoosing)
        {
            deck.Pick(deck.Offer.OrderBy(RankCard).First());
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

        bool canWin = _style == HeistPlayStyle.Attacks && isStageGoal && _game.War.Odds == FightOdds.Winning;

        if (canWin && _game.AttackOwner() == HeistFailure.None)
        {
            return;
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
            Buy(wish.Value);
        }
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
            return Cheapest(
                s_ant, s_soldier, s_jaw, s_walk, s_mouth, s_crit, s_hole, s_picker, s_anyRule, s_errand, s_boss,
                s_honey, s_wing, s_bag, s_road, s_hole2);
        }

        if (_style == HeistPlayStyle.AntsOnly)
        {
            return Cheapest(s_ant, s_soldier);
        }

        HeistWish? wish = bottleneck switch
        {
            "깨물기" => Cheapest(s_jaw, s_mouth, s_crit),
            "걷기" => Cheapest(s_walk, s_road, s_wing, s_bag, s_mouth, s_ant),
            "구멍" => Cheapest(s_hole, s_honey, s_hole2, s_mouth),
            "줍기" => Cheapest(s_picker, s_ant),
            _ => null
        };

        if (wish != null)
        {
            return wish;
        }

        return bottleneck == "자리"
            ? Cheapest(s_jaw, s_mouth, s_deal)
            : Cheapest(s_ant, s_soldier, s_wing, s_mouth, s_deal, s_errand, s_boss, s_bag, s_road);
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

    private void Buy(HeistWish wish)
    {
        _ = wish.Purchase.HasValue ? _game.Buy(wish.Purchase.Value) : _game.BuyShopItem(wish.Category.Value);
    }
}
