// 짐 하나를 정산한 결과를 담는다.
public readonly struct Delivery
{
    public Money Amount { get; }
    public Money Balance { get; }

    public Delivery(Money amount, Money balance)
    {
        Amount = amount;
        Balance = balance;
    }
}
