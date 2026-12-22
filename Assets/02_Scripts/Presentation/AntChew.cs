using UnityEngine;

// 개미 한 마리가 깨무는 동안의 몸짓과 부스러기가 튀는 때를 맡는다.
public class AntChew
{
    private const int RamCrumbs = 3;
    private const int PullCrumbs = 2;

    private readonly AntBodyView _body;
    private readonly CrumbView _crumbs;
    private double _biteSeconds;
    private int _pullTurns;

    public AntChew(AntBodyView body, CrumbView crumbs)
    {
        _body = body;
        _crumbs = crumbs;
    }

    // 다음 깨물기를 처음부터 센다.
    public void Reset() => _biteSeconds = 0d;

    public void Advance(double remainingSeconds, Vector2 mouth, float footY, Color crumbColor)
    {
        if (_biteSeconds <= 0d)
        {
            _biteSeconds = System.Math.Max(remainingSeconds, 0.01d);
            _pullTurns = 0;
            _crumbs.Burst(mouth, footY, RamCrumbs, crumbColor);
        }

        float progress = Mathf.Clamp01(1f - (float)(remainingSeconds / _biteSeconds));
        _body.Bite(progress);
        int turns = _body.CountPullTurns(progress);

        if (turns > _pullTurns)
        {
            _pullTurns = turns;
            _crumbs.Burst(mouth, footY, PullCrumbs, crumbColor);
        }
    }
}
