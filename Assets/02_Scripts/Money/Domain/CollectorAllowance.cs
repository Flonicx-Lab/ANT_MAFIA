using System;

// 수금개미들이 지금 주울 수 있는 몫을 쌓고 쓴다. 걷는 동안에도 쌓여 걸음이 버는 속도를 바꾸지 않는다.
public class CollectorAllowance
{
    private const decimal HoldSeconds = 3m;

    public decimal Amount { get; private set; }

    internal void Accrue(decimal amountPerSecond, double seconds)
    {
        Amount = Math.Min(amountPerSecond * HoldSeconds, Amount + (amountPerSecond * (decimal)seconds));
    }

    internal void Spend(decimal amount) => Amount -= amount;
}
