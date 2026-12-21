using System;

// 음수가 될 수 없는 금액을 나타낸다.
public readonly struct Money
{
    public decimal Amount { get; }

    public Money(decimal amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "금액은 음수가 될 수 없다.");
        }

        Amount = amount;
    }

    public bool CanAfford(Money cost) => Amount >= cost.Amount;

    public Money Add(Money other) => new Money(Amount + other.Amount);

    public Money Subtract(Money other) => new Money(Amount - other.Amount);
}
