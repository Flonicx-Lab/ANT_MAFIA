using System;

// 바닥의 돈을 줍고, 수금개미의 몫과 금고를 맡는다.
public class MoneyManager
{
    private readonly HeistWorld _world;
    private readonly CollectorAllowance _allowance = new();
    private readonly IncomeMeter _income = new();

    public Money Balance => _world.Purse.Balance;
    public Money GroundMoney => _world.Purse.GroundMoney;
    public Money Debt => _world.Purse.Debt;
    public TributeSafe Safe => _world.Safe;

    // 이 판을 연 뒤 바닥에 떨어진 돈을 모두 더한 값이다.
    public decimal DroppedAmount => _world.Purse.DroppedAmount;
    public decimal CollectorAllowance => _allowance.Amount;

    // 수금개미가 모두 1초에 줍는 값이다.
    public decimal CollectRate => _world.Stats.CalculateCollectRate(ReferenceAmount, _income.PerSecond);

    // 줍는 속도의 기준으로, 달을 뺀 가장 뒤쪽 장물의 한 입 값이다.
    public decimal ReferenceAmount
    {
        get
        {
            int lootIndex = Math.Min((int)_world.Locks.Unlocked, (int)LootKind.Car);

            return _world.Prices.Loots[lootIndex].PiecePrice * (1 + _world.Levels.GetCappedCount(HeistPurchase.Mouth));
        }
    }

    public MoneyManager(HeistWorld world)
    {
        _world = world;
    }

    public bool CanPay(Money cost) => _world.CanPay(cost);

    // 바닥에 있는 만큼만 줍고 바닥에서 줄어든 값을 돌려준다. 외상이 있으면 그것부터 줄어든다.
    public decimal Collect(decimal amount) => _world.Purse.PickUp(amount, _world.Cards.Loadout.PickupMoneyRatio);

    // 수금개미가 동전에 닿았을 때 부른다. 쌓인 몫과 바닥 돈을 넘지 않는다.
    public decimal CollectByCollector(decimal amount)
    {
        // 달의 돈은 화면이 터뜨리며 한 번에 줍는다.
        if (_world.IsFinished)
        {
            return 0m;
        }

        decimal collected = Collect(Math.Min(amount, CollectorAllowance));
        _allowance.Spend(collected);

        return collected;
    }

    public Money EmptySafe() => _world.IsFinished ? new Money(0m) : Safe.EmptyInto(_world.Purse);

    internal void Advance(double seconds)
    {
        _income.Advance(_world.Purse.DroppedAmount, seconds);
        _allowance.Accrue(CollectRate, seconds);
    }
}
