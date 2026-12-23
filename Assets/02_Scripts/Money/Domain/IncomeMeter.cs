// 요즘 바닥에 떨어진 돈이 1초에 얼마인지 잰다.
public class IncomeMeter
{
    private const int WindowSeconds = 10;

    // 1초마다 그때까지 떨어진 돈을 적는다. 가장 오래된 칸이 늘 10초보다 앞이게 하나 더 둔다.
    private readonly decimal[] _droppedBySecond = new decimal[WindowSeconds + 1];
    private double _seconds;
    private int _index;

    public decimal PerSecond { get; private set; }

    internal void Advance(decimal droppedAmount, double seconds)
    {
        _seconds += seconds;
        PerSecond = (droppedAmount - _droppedBySecond[_index]) / WindowSeconds;

        for (; _seconds >= 1d; _seconds -= 1d)
        {
            _droppedBySecond[_index] = droppedAmount;
            _index = (_index + 1) % _droppedBySecond.Length;
        }
    }
}
