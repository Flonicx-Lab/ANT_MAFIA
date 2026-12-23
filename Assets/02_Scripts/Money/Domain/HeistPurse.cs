using System;

// 한 판의 보유 돈, 바닥 돈, 외상을 옮긴다. 들어온 돈은 외상부터 갚는다.
public class HeistPurse
{
    public Money Balance { get; private set; } = new(0m);

    // 구멍에 들어갔지만 아직 줍지 않은 돈이다.
    public Money GroundMoney { get; private set; } = new(0m);
    public Money Debt { get; private set; } = new(0m);

    // 이 판을 연 뒤 바닥에 떨어진 돈을 모두 더한 값이다. 주워도 줄지 않고 저장하지 않는다.
    public decimal DroppedAmount { get; private set; }

    public bool HasDebt => Debt.Amount > 0m;

    internal void Restore(HeistSnapshot snapshot)
    {
        Balance = snapshot.Balance;
        GroundMoney = snapshot.GroundMoney;
        Debt = snapshot.Debt;
    }

    // 돈이 모자라면 아무것도 바꾸지 않고 거짓을 돌려준다.
    internal bool TryPay(Money cost)
    {
        if (!Balance.CanAfford(cost))
        {
            return false;
        }

        Balance = Balance.Subtract(cost);

        return true;
    }

    internal void Borrow(Money cost) => Debt = Debt.Add(cost);

    internal void DropToGround(Money amount)
    {
        GroundMoney = GroundMoney.Add(amount);
        DroppedAmount += amount.Amount;
    }

    // 바닥에 있는 만큼만 줍고 바닥에서 줄어든 값을 돌려준다. 들어오는 돈은 거기에 moneyRatio를 곱한 값이다.
    internal decimal PickUp(decimal amount, decimal moneyRatio)
    {
        Money collected = new(Math.Min(amount, GroundMoney.Amount));
        GroundMoney = GroundMoney.Subtract(collected);
        Receive(new Money(collected.Amount * moneyRatio));

        return collected.Amount;
    }

    internal void Receive(Money amount)
    {
        Money repaid = new(Math.Min(amount.Amount, Debt.Amount));
        Debt = Debt.Subtract(repaid);
        Balance = Balance.Add(amount.Subtract(repaid));
    }
}
