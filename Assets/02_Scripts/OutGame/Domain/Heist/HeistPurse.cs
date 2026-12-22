using System;

// 한 판의 보유 돈, 바닥 돈, 외상을 옮긴다. 들어온 돈은 외상부터 갚는다.
public class HeistPurse
{
    public Money Balance { get; private set; } = new(0m);

    // 구멍에 들어갔지만 아직 줍지 않은 돈이다.
    public Money GroundMoney { get; private set; } = new(0m);
    public Money Debt { get; private set; } = new(0m);

    public bool HasDebt => Debt.Amount > 0m;

    public void Restore(HeistSnapshot snapshot)
    {
        Balance = snapshot.Balance;
        GroundMoney = snapshot.GroundMoney;
        Debt = snapshot.Debt;
    }

    // 돈이 모자라면 아무것도 바꾸지 않고 거짓을 돌려준다.
    public bool TryPay(Money cost)
    {
        if (!Balance.CanAfford(cost))
        {
            return false;
        }

        Balance = Balance.Subtract(cost);

        return true;
    }

    public void Borrow(Money cost) => Debt = Debt.Add(cost);

    public void DropToGround(Money amount) => GroundMoney = GroundMoney.Add(amount);

    // 바닥에 있는 만큼만 줍고 주운 값을 돌려준다. 외상을 갚은 몫도 주운 값에 든다.
    public decimal PickUp(decimal amount)
    {
        Money collected = new(Math.Min(amount, GroundMoney.Amount));
        GroundMoney = GroundMoney.Subtract(collected);
        Receive(collected);

        return collected.Amount;
    }

    public void Receive(Money amount)
    {
        Money repaid = new(Math.Min(amount.Amount, Debt.Amount));
        Debt = Debt.Subtract(repaid);
        Balance = Balance.Add(amount.Subtract(repaid));
    }
}
