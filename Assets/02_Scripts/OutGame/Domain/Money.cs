using System;

// 음수가 될 수 없는 금액을 나타낸다.
public readonly struct Money
{
    private const decimal CentsPerDollar = 100m;
    private const decimal WholeDollarAmount = 100m; // 이 금액부터 센트를 적지 않는다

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

    // 내야 하는 돈이다. 살 수 없는 값이 살 수 있어 보이지 않게 올린다.
    public string ToCostText()
    {
        decimal shown = Amount >= WholeDollarAmount
            ? Math.Ceiling(Amount)
            : Math.Ceiling(Amount * CentsPerDollar) / CentsPerDollar;

        return ToText(shown);
    }

    // 가진 돈이다. 모자란 돈이 넉넉해 보이지 않게 버린다.
    public string ToOwnedText()
    {
        decimal shown = Amount >= WholeDollarAmount
            ? Math.Floor(Amount)
            : Math.Floor(Amount * CentsPerDollar) / CentsPerDollar;

        return ToText(shown);
    }

    // 센트가 있으면 늘 두 자리로 적어 $1.2처럼 끊겨 보이지 않게 한다.
    private static string ToText(decimal shown)
    {
        return shown == decimal.Truncate(shown) ? $"${shown:#,##0}" : $"${shown:#,##0.00}";
    }
}
