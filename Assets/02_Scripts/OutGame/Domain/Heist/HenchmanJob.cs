// 부하 하나가 달까지 온 뒤 되풀이하는 일의 때를 센다. 화면은 이 시계로 몸을 움직여 타격이 어긋나지 않는다.
public class HenchmanJob
{
    private readonly double _periodSeconds;
    private double _arrivingSeconds;

    public double ArriveSeconds { get; }

    // 한 번의 일을 시작하고 타격까지다.
    public double StrikeSeconds { get; }

    // 0이면 막 나타났고 1이면 일할 자리에 왔다.
    public double ArrivalRatio => 1d - (_arrivingSeconds / ArriveSeconds);

    public bool HasArrived => _arrivingSeconds <= 0d;

    // 달을 들 때가 되면 하던 한 번까지만 하고 멈춘다.
    public bool IsWorking { get; private set; }

    // 이번 한 번의 일에서 흐른 시간이다.
    public double ElapsedSeconds { get; private set; }

    public int StrikeCount { get; private set; }

    public bool HasStruck => IsWorking && ElapsedSeconds >= StrikeSeconds;

    // 타격한 뒤 다음 한 번을 시작할 때까지를 0에서 1로 잰다.
    public double RestRatio => HasStruck
        ? (ElapsedSeconds - StrikeSeconds) / (_periodSeconds - StrikeSeconds)
        : 0d;

    public HenchmanJob(double periodSeconds, double strikeSeconds, double arriveSeconds)
    {
        _periodSeconds = periodSeconds;
        StrikeSeconds = strikeSeconds;
        ArriveSeconds = arriveSeconds;
        _arrivingSeconds = arriveSeconds;
    }

    // 이어 연 판에서는 이미 일할 자리에 있다.
    public void SkipArrival() => _arrivingSeconds = 0d;

    // 이번에 타격했으면 참이다. 일감이 없으면 아직 타격하지 않은 한 번은 그만둔다.
    public bool Advance(double seconds, bool hasWork)
    {
        if (!HasArrived)
        {
            _arrivingSeconds -= seconds;
            return false;
        }

        bool hadStruck = HasStruck;

        if (!hasWork && !hadStruck)
        {
            IsWorking = false;
            ElapsedSeconds = 0d;
            return false;
        }

        IsWorking = true;
        ElapsedSeconds += seconds;

        if (ElapsedSeconds >= _periodSeconds)
        {
            ElapsedSeconds = hasWork ? ElapsedSeconds - _periodSeconds : 0d;
            IsWorking = hasWork;
            return false;
        }

        if (hadStruck || !HasStruck)
        {
            return false;
        }

        StrikeCount++;

        return true;
    }
}
