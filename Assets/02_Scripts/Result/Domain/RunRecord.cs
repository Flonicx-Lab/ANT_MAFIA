// 서버가 잰 이번 판의 걸린 시간과 계정의 가장 빠른 기록을 담는다.
public class RunRecord
{
    // 시작 시각이 없는 판이면 null이다.
    public decimal? ClearSeconds { get; }

    // 이 계정에 기록이 하나도 없으면 null이다.
    public decimal? BestSeconds { get; }

    public bool IsRecorded => ClearSeconds.HasValue;
    public bool IsNewBest => ClearSeconds.HasValue && ClearSeconds == BestSeconds;

    public RunRecord(decimal? clearSeconds, decimal? bestSeconds)
    {
        ClearSeconds = clearSeconds;
        BestSeconds = bestSeconds;
    }
}
