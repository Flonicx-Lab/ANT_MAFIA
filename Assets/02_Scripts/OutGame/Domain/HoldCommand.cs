// 누르고 있는 시간을 정해진 간격의 지휘 횟수로 바꾼다.
public class HoldCommand
{
    private readonly float _intervalSeconds;
    private float _elapsedSeconds;

    public HoldCommand(float intervalSeconds)
    {
        _intervalSeconds = intervalSeconds;
    }

    // 새로 누르기 시작할 때 불러 이전에 쌓인 시간을 버린다.
    public void Reset()
    {
        _elapsedSeconds = 0f;
    }

    public int Advance(float seconds)
    {
        _elapsedSeconds += seconds;
        int count = (int)(_elapsedSeconds / _intervalSeconds);
        _elapsedSeconds -= count * _intervalSeconds;

        return count;
    }
}
