using System;

// 덩어리로만 알려지는 음악의 재생 위치를 매끄럽게 잇고, 귀에 들리는 박자와 얼마나 어긋났는지 잰다.
public class MusicClock
{
    private const int SmoothCount = 200; // 이만큼의 프레임을 평균해, 덩어리가 들쭉날쭉 섞여도 박자가 떨리지 않는다
    private const double LostBlocks = 1.25d; // 이보다 크게 벌어지면 곡이 멈췄거나 건너뛴 것이라 처음부터 다시 잰다

    private readonly double _firstBeatSeconds;
    private readonly double _intervalSeconds;
    private readonly double _blockSeconds;
    private readonly double _latencySeconds;
    private double _position;
    private int _count;

    // blockSeconds마다 한 번 위치가 바뀌고, 낸 소리는 latencySeconds 뒤에 들린다.
    public MusicClock(double firstBeatSeconds, double intervalSeconds, double blockSeconds, double latencySeconds)
    {
        _firstBeatSeconds = firstBeatSeconds;
        _intervalSeconds = intervalSeconds;
        _blockSeconds = blockSeconds;
        _latencySeconds = latencySeconds;
    }

    // 지금 틀면 leadSeconds 뒤에 누를 박자가 들리는, 곡에서 가장 앞선 자리다.
    public double FindStart(double leadSeconds)
    {
        double start = _firstBeatSeconds + _latencySeconds - leadSeconds;

        return start - (Math.Floor(start / _intervalSeconds) * _intervalSeconds);
    }

    // 읽은 값은 덩어리의 앞이므로 가운데로 고쳐 읽는다. 곡이 건너뛰거나 멈췄으면 바로 따라간다.
    public void Follow(double readSeconds, double deltaSeconds)
    {
        double middle = readSeconds + (_blockSeconds * 0.5d);
        _position += deltaSeconds;
        double gap = middle - _position;
        _count = Math.Abs(gap) > _blockSeconds * LostBlocks ? 1 : Math.Min(_count + 1, SmoothCount);
        _position += gap / _count;
    }

    // 화면이 말하는 박자까지의 시간이 들리는 박자보다 얼마나 긴지다. 가장 가까운 박자와 견준다.
    public double CalculateDrift(double secondsToBeat)
    {
        double heard = _position - _latencySeconds;
        double beats = (heard + secondsToBeat - _firstBeatSeconds) / _intervalSeconds;

        return (beats - Math.Round(beats)) * _intervalSeconds;
    }
}
