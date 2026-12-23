using System;

// 바닥의 돈을 줍고, 수금개미의 몫과 금고를 맡는다.
public class MoneyManager
{
    private readonly HeistPriceTable _prices;
    private readonly CrewStats _stats;
    private readonly CrewLevels _levels;
    private readonly AntCrew _crew;
    private readonly LootLocks _locks;
    private readonly HeistPurse _purse;
    private readonly HeistCards _cards;
    private readonly HenchmanCrew _henchmen;
    private readonly HeistEnding _ending;
    private readonly CollectorAllowance _allowance = new();
    private readonly IncomeMeter _income = new();

    public Money Balance => _purse.Balance;
    public Money GroundMoney => _purse.GroundMoney;
    public Money Debt => _purse.Debt;
    public TributeSafe Safe { get; }

    // 이 판을 연 뒤 바닥에 떨어진 돈을 모두 더한 값이다.
    public decimal DroppedAmount => _purse.DroppedAmount;
    public decimal CollectorAllowance => _allowance.Amount;

    // 수금개미가 모두 1초에 줍는 값이다.
    public decimal CollectRate => _stats.CalculateCollectRate(ReferenceAmount, _income.PerSecond);

    // 줍는 속도의 기준으로, 달을 뺀 가장 뒤쪽 장물의 한 입 값이다.
    public decimal ReferenceAmount
    {
        get
        {
            int lootIndex = Math.Min((int)_locks.Unlocked, (int)LootKind.Car);

            return _prices.Loots[lootIndex].PiecePrice * (1 + _levels.GetCappedCount(HeistPurchase.Mouth));
        }
    }

    // 구멍에 들어갔거나 들어가는 중이어서 곧 주울 돈이다.
    internal Money UnpaidMoney => GroundMoney.Add(
        new Money(_cards.Skills.FlyingAmount + _henchmen.FlyingAmount + _crew.CarriedAmount));

    // 각설탕을 놓을 돈도, 들어올 돈도 없다.
    internal bool IsBroke => !CanPay(new Money(_prices.Loots[(int)LootKind.Sugar].PlaceCost))
        && UnpaidMoney.Amount == 0m;

    public MoneyManager(HeistPriceTable prices, CrewStats stats, CrewLevels levels, AntCrew crew, LootLocks locks,
        HeistPurse purse, TributeSafe safe, HeistCards cards, HenchmanCrew henchmen, HeistEnding ending)
    {
        _prices = prices;
        _stats = stats;
        _levels = levels;
        _crew = crew;
        _locks = locks;
        _purse = purse;
        Safe = safe;
        _cards = cards;
        _henchmen = henchmen;
        _ending = ending;
    }

    public bool CanPay(Money cost) => !_ending.IsFinished && Balance.CanAfford(cost);

    // 바닥에 있는 만큼만 줍고 바닥에서 줄어든 값을 돌려준다. 외상이 있으면 그것부터 줄어든다.
    public decimal Collect(decimal amount) => _purse.PickUp(amount, _cards.Loadout.PickupMoneyRatio);

    // 수금개미가 동전에 닿았을 때 부른다. 쌓인 몫과 바닥 돈을 넘지 않는다.
    public decimal CollectByCollector(decimal amount)
    {
        // 달의 돈은 화면이 터뜨리며 한 번에 줍는다.
        if (_ending.IsFinished)
        {
            return 0m;
        }

        decimal collected = Collect(Math.Min(amount, CollectorAllowance));
        _allowance.Spend(collected);

        return collected;
    }

    public Money EmptySafe() => _ending.IsFinished ? new Money(0m) : Safe.EmptyInto(_purse);

    internal void Advance(double seconds)
    {
        _income.Advance(_purse.DroppedAmount, seconds);
        _allowance.Accrue(CollectRate, seconds);
    }
}
