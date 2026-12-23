using System;

// 통째로 옮기는 박자의 시각을 따라 입력을 성공과 실패로 판정하고 맞춘 횟수를 센다.
public class BeatJudge
{
    private const decimal SlackSeconds = 0.05m; // 이보다 크게 앞당기면 누를 틈이 줄어든다

    private readonly decimal _leadSeconds;
    private readonly decimal _intervalSeconds;
    private readonly decimal _toleranceSeconds;
    private readonly int _beatCount;
    private decimal _elapsedSeconds;
    private int _passedBeats;
    private bool _isBeatJudged;

    public int HitCount { get; private set; }
    public bool IsArrived => HitCount >= _beatCount;

    // 지금 판정할 박자의 중심까지 남은 초다. 중심이 지났으면 음수다.
    public decimal SecondsToCenter => CalculateCenter() - _elapsedSeconds;

    // 판정이 끝난 박자는 중심이 지났어도 다음 박자로 넘어가기 전까지 그대로 둔다.
    public bool IsJudgingBeat => !IsArrived && !_isBeatJudged;

    private decimal HalfWindow => _intervalSeconds / 2m;

    // 첫 박자 중심은 모여드는 시간에서 한 박자 뒤다.
    public BeatJudge(decimal leadSeconds, decimal intervalSeconds, decimal toleranceSeconds, int beatCount)
    {
        _leadSeconds = leadSeconds;
        _intervalSeconds = intervalSeconds;
        _toleranceSeconds = toleranceSeconds;
        _beatCount = beatCount;
    }

    // 놓친 박자는 실패이므로 시간 경과가 결과를 낳을 수 있다.
    public BeatResult Advance(decimal seconds)
    {
        if (IsArrived)
        {
            return BeatResult.None;
        }

        _elapsedSeconds += seconds;

        while (_elapsedSeconds >= CalculateCenter() + HalfWindow)
        {
            if (!_isBeatJudged)
            {
                return Fail();
            }

            _isBeatJudged = false;
            _passedBeats++;
        }

        return BeatResult.None;
    }

    // 중심이 들리는 박자보다 driftSeconds만큼 늦다. 원이 줄어드는 중에 크게 어긋났으면 앞당기지 않고 다음 박자로 미룬다.
    public void Align(decimal driftSeconds)
    {
        bool isTooSoon = driftSeconds > SlackSeconds && SecondsToCenter - driftSeconds < _intervalSeconds;
        _elapsedSeconds += isTooSoon ? driftSeconds - _intervalSeconds : driftSeconds;
    }

    // 박자마다 첫 입력만 판정하고, 첫 입력 범위가 열리기 전의 입력은 받지 않는다.
    public BeatResult Press()
    {
        decimal gap = Math.Abs(_elapsedSeconds - CalculateCenter());

        if (IsArrived || _isBeatJudged || gap > HalfWindow)
        {
            return BeatResult.None;
        }

        _isBeatJudged = true;

        if (gap > _toleranceSeconds)
        {
            return Fail();
        }

        HitCount++;

        return IsArrived ? BeatResult.Arrived : BeatResult.Success;
    }

    private decimal CalculateCenter() => _leadSeconds + (_intervalSeconds * (_passedBeats + 1));

    // 구제 없이 모여드는 것부터 다시 시작한다.
    private BeatResult Fail()
    {
        _elapsedSeconds = 0m;
        _isBeatJudged = false;
        _passedBeats = 0;
        HitCount = 0;

        return BeatResult.Failed;
    }
}
