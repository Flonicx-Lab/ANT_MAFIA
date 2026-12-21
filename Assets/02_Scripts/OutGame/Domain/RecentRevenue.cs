using System.Collections.Generic;

// 누적 매출이 늘어난 때를 기억해 최근 10초 동안 번 돈을 센다.
public class RecentRevenue
{
    public const int WindowSeconds = 10;

    private readonly Queue<Income> _incomes = new();
    private decimal _elapsedSeconds;
    private decimal _lastTotal;
    private bool _hasLastTotal;

    public decimal Amount { get; private set; }

    // 처음 받은 누적 매출은 저장에서 이어 온 값이라 이번에 번 돈으로 세지 않는다.
    public void Record(Money totalRevenue)
    {
        decimal income = totalRevenue.Amount - _lastTotal;
        _lastTotal = totalRevenue.Amount;

        if (!_hasLastTotal)
        {
            _hasLastTotal = true;
            return;
        }

        if (income <= 0m)
        {
            return;
        }

        _incomes.Enqueue(new Income(income, _elapsedSeconds + WindowSeconds));
        Amount += income;
    }

    // 이번에 10초가 지나 빠진 매출이 있으면 참을 돌려준다.
    public bool Advance(decimal seconds)
    {
        _elapsedSeconds += seconds;
        bool hasExpired = false;

        while (_incomes.Count > 0 && _incomes.Peek().ExpireTime <= _elapsedSeconds)
        {
            Amount -= _incomes.Dequeue().Amount;
            hasExpired = true;
        }

        return hasExpired;
    }

    public void Clear()
    {
        _incomes.Clear();
        Amount = 0m;
    }

    private readonly struct Income
    {
        public decimal Amount { get; }
        public decimal ExpireTime { get; }

        public Income(decimal amount, decimal expireTime)
        {
            Amount = amount;
            ExpireTime = expireTime;
        }
    }
}
