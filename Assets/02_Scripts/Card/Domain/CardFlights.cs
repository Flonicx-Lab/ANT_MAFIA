using System.Collections.Generic;

// 카드가 뜯어 구멍으로 날아가는 조각의 값과 남은 시간이다. 닿기 전에는 돈이 아니다.
public class CardFlights
{
    private readonly List<(decimal Amount, int Pieces, double RemainingSeconds)> _flights = new();

    public decimal FlyingAmount
    {
        get
        {
            decimal amount = 0m;

            foreach ((decimal flying, int _, double _) in _flights)
            {
                amount += flying;
            }

            return amount;
        }
    }

    internal void Launch(decimal amount, int pieces, double seconds) => _flights.Add((amount, pieces, seconds));

    // 이번에 닿은 값과 조각 수를 돌려준다.
    public (decimal Amount, int Pieces) Advance(double seconds)
    {
        (decimal Amount, int Pieces) arrived = (0m, 0);

        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            (decimal amount, int pieces, double remainingSeconds) = _flights[i];

            if (remainingSeconds > seconds)
            {
                _flights[i] = (amount, pieces, remainingSeconds - seconds);
                continue;
            }

            arrived = (arrived.Amount + amount, arrived.Pieces + pieces);
            _flights.RemoveAt(i);
        }

        return arrived;
    }
}
