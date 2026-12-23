// 차지한 구역이 바치는 상납금을 모아 두고, 꺼내지 않은 상납금에 이자를 붙인다.
public class TributeSafe
{
    private readonly HeistPriceTable _prices;

    public Money Tribute { get; private set; } = new(0m);
    public Money Interest { get; private set; } = new(0m);
    public Money Amount => Tribute.Add(Interest);

    // 화면은 이 시간에 맞춰 봉투를 든 개미를 보낸다. 저장하지 않는다.
    public double SecondsToTribute { get; private set; }

    public TributeSafe(HeistPriceTable prices)
    {
        _prices = prices;
        SecondsToTribute = prices.Tuning.TributePeriodSeconds;
    }

    // 상납금은 차지한 값에 비례한다. 처음 구역은 우리 집이라 바치지 않는다.
    public decimal CalculateTribute(int stageIndex)
    {
        decimal amount = 0m;

        for (int i = 1; i <= stageIndex; i++)
        {
            amount += _prices.Stages[i].ExpandCost * _prices.Tuning.TributeCostRatio;
        }

        return amount;
    }

    // 이자에는 이자가 붙지 않는다. 켜 두기만 해도 돈이 끝없이 불어나는 것을 막는다.
    internal void Advance(double seconds, int stageIndex)
    {
        if (stageIndex == 0)
        {
            return;
        }

        SecondsToTribute -= seconds;

        if (SecondsToTribute <= 0d)
        {
            SecondsToTribute += _prices.Tuning.TributePeriodSeconds;
            Interest = Interest.Add(new Money(Tribute.Amount * _prices.Tuning.SafeInterestRatio));
            Tribute = Tribute.Add(new Money(CalculateTribute(stageIndex)));
        }
    }

    // 모두 꺼내 지갑에 넣고 꺼낸 값을 돌려준다. 외상이 있으면 그것부터 줄어든다.
    internal Money EmptyInto(HeistPurse purse)
    {
        Money amount = Amount;
        purse.Receive(amount);
        Tribute = new Money(0m);
        Interest = new Money(0m);

        return amount;
    }

    internal void Restore(HeistSnapshot snapshot)
    {
        Tribute = snapshot.SafeTribute;
        Interest = snapshot.SafeInterest;
    }
}
