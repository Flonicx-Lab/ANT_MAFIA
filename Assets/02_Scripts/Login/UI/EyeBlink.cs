using UnityEngine;

// 눈 깜박임 한 가지의 빠르기와 깊이다.
public readonly struct EyeBlink
{
    // 1은 다 감은 것이다.
    private readonly float _depthRatio;
    private readonly float _closeSeconds;
    private readonly float _holdSeconds;
    private readonly float _openSeconds;

    private EyeBlink(float depthRatio, float closeSeconds, float holdSeconds, float openSeconds)
    {
        _depthRatio = depthRatio;
        _closeSeconds = closeSeconds;
        _holdSeconds = holdSeconds;
        _openSeconds = openSeconds;
    }

    public static EyeBlink Quick => new(1f, 0.08f, 0.04f, 0.16f);

    // 살피듯 천천히 가늘게 뜬다.
    public static EyeBlink Narrow => new(0.6f, 0.4f, 0.8f, 0.35f);

    public float Seconds => _closeSeconds + _holdSeconds + _openSeconds;

    // 시작한 지 elapsed초에 눈꺼풀이 내려온 정도다.
    public float FindLidRatio(float elapsed)
    {
        float closing = elapsed / _closeSeconds;
        float opening = (Seconds - elapsed) / _openSeconds;

        return _depthRatio * Mathf.SmoothStep(0f, 1f, Mathf.Min(closing, opening));
    }
}
