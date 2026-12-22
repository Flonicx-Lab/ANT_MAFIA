// 개미가 미끄럼틀 위 끝에 내려놓아 구멍으로 굴러가는 짐 하나다.
public class SlideCargo
{
    public decimal Amount { get; }
    public int Pieces { get; }
    public double TotalSeconds { get; }
    public double RemainingSeconds { get; private set; }

    // 이 짐이 미끄럼틀 끝에 닿았을 때 구멍 앞에 이미 서 있던 개미 가운데 아직 놓지 못한 수다.
    public int AntsAhead { get; private set; }
    public bool IsWaiting { get; private set; }

    public SlideCargo(decimal amount, double seconds, int pieces)
    {
        Pieces = pieces;
        Amount = amount;
        TotalSeconds = seconds;
        RemainingSeconds = seconds;
    }

    // 이번에 미끄럼틀 끝에 닿았으면 참이다.
    public bool Roll(double seconds)
    {
        if (IsWaiting)
        {
            return false;
        }

        RemainingSeconds -= seconds;

        return RemainingSeconds <= 0d;
    }

    public void Wait(int antsAhead)
    {
        RemainingSeconds = 0d;
        IsWaiting = true;
        AntsAhead = antsAhead;
    }

    public void LetAntPass()
    {
        if (AntsAhead > 0)
        {
            AntsAhead--;
        }
    }
}
