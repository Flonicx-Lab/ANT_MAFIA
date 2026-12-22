using System.Collections.Generic;

// 카드가 뜯어 구멍으로 날아가는 조각의 값과 남은 시간이다. 닿기 전에는 돈이 아니다.
public class CardFlights
{
    private readonly List<(decimal Amount, double RemainingSeconds)> _flights = new();

    public decimal FlyingAmount
    {
        get
        {
            decimal amount = 0m;

            foreach ((decimal flying, double _) in _flights)
            {
                amount += flying;
            }

            return amount;
        }
    }

    public void Launch(decimal amount, double seconds) => _flights.Add((amount, seconds));

    // 이번에 닿은 값을 돌려준다.
    public decimal Advance(double seconds)
    {
        decimal arrived = 0m;

        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            (decimal amount, double remainingSeconds) = _flights[i];

            if (remainingSeconds > seconds)
            {
                _flights[i] = (amount, remainingSeconds - seconds);
                continue;
            }

            arrived += amount;
            _flights.RemoveAt(i);
        }

        return arrived;
    }
}
