using UnityEngine;

// 게임 시간을 멈추고, 풀 때 멈추기 전 배율로 되돌린다. 멈춘 동안의 기한은 실제 시간으로 잰다.
public class TimeScalePause
{
    private float _timeScaleBeforePause = 1f;
    private float _endRealTime;

    public bool IsPaused { get; private set; }

    public bool HasEnded => IsPaused && Time.unscaledTime >= _endRealTime;

    // 기한이 무한이면 Resume을 부를 때까지 멈춰 있다.
    public void Pause(float durationSeconds)
    {
        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        _endRealTime = Time.unscaledTime + durationSeconds;
        IsPaused = true;
    }

    public void Resume()
    {
        Time.timeScale = _timeScaleBeforePause;
        IsPaused = false;
    }
}
