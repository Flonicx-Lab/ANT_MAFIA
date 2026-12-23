using UnityEngine;

// 개미 한 마리가 엔진의 도착 시각을 지키면서 저마다 다른 박자로 걷는 빠르기를 정한다.
public class AntPace
{
    private const float RunSpeed = 10f;
    private const float LatestPaceRatio = 1.6f; // 놓느라 늦은 개미가 제 걸음보다 이만큼까지만 서두른다
    private const float QueueSpeed = 2.2f;
    private const float QueueCatchUpRate = 3f;
    private const float SwingRatio = 0.14f;
    private const float SwingSpeed = 2.3f;
    private const float SlowestClock = (float)ColonyAnt.BruisedPace; // 멍든 개미의 남은 시간은 이만큼 천천히 준다
    private const float SteadySeconds = 0.5f; // 도착이 가까우면 빠르기를 흔들지 않는다
    private const float RhythmSpread = 0.14f;
    private const float RhythmStep = 0.618f; // 이웃한 번호끼리 박자가 멀어지는 값이다

    private readonly int _lane;
    private float _stateSeconds;
    private float _remainingSeconds;
    private float _clockRate = 1f; // 걸음이 빨라지는 카드는 엔진의 남은 시간을 이만큼 빨리 줄인다
    private float _fastestSpeed;

    // 1을 가운데로 개미마다 조금씩 다르다.
    public float Rhythm { get; }

    public AntPace(int lane)
    {
        _lane = lane;
        Rhythm = 1f + (((lane * RhythmStep % 1f) - 0.5f) * 2f * RhythmSpread);
    }

    // 새로 걷기 시작할 때 부른다.
    public void Restart(double seconds)
    {
        _stateSeconds = (float)seconds;
        _remainingSeconds = (float)seconds;
        _fastestSpeed = 0f;
    }

    // 매 프레임 부른다. 엔진의 시간이 실제의 몇 배로 가는지 잰다.
    public void Observe(double remainingSeconds, float deltaSeconds)
    {
        float remaining = Mathf.Max(0f, (float)remainingSeconds);

        // 0에서 멈춘 시간으로는 빠르기를 잴 수 없다.
        if (deltaSeconds > 0f && remaining > 0f && remaining < _remainingSeconds)
        {
            _clockRate = Mathf.Max(SlowestClock, (_remainingSeconds - remaining) / deltaSeconds);
        }

        _remainingSeconds = remaining;
    }

    // 남은 길을 남은 시간으로 나눈다. 늦은 개미는 순간이동하지 않고 달리고, 그래도 늦으면 다음 일을 하며 마저 간다.
    public float CalculateStep(float length, float deltaSeconds)
    {
        // 멈춘 동안에는 0을 0으로 나누게 된다.
        if (deltaSeconds <= 0f)
        {
            return 0f;
        }

        if (_fastestSpeed == 0f)
        {
            float pace = length / Mathf.Max(0.1f, _stateSeconds);
            _fastestSpeed = Mathf.Max(RunSpeed, pace * LatestPaceRatio);
        }

        float clockSeconds = deltaSeconds * _clockRate;
        float step = length * clockSeconds / (_remainingSeconds + clockSeconds);

        if (_remainingSeconds > SteadySeconds)
        {
            step *= 1f + (SwingRatio * Mathf.Sin((Time.time * SwingSpeed * Rhythm) + _lane));
        }

        return Mathf.Min(step, _fastestSpeed * clockSeconds);
    }

    // 멀리 있을수록 빨리 걸어 무리를 따라잡는다.
    public static float CalculateQueueStep(float length, float deltaSeconds)
    {
        return Mathf.Clamp(length * QueueCatchUpRate, QueueSpeed, RunSpeed) * deltaSeconds;
    }
}
