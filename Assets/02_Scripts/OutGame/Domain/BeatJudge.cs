using System;

// 집결 박자의 시각을 따라 입력을 성공과 실패로 판정하고 본체의 진행 칸을 센다.
public class BeatJudge
{
    private const decimal JoinSeconds = 1m;
    private const decimal BeatInterval = 1m;
    private const decimal SuccessTolerance = 0.15m;
    private const decimal InputHalfWindow = 0.5m;
    private const int CellsPerSuccess = 2;
    private const int TotalCells = 6;

    private decimal _elapsedSeconds;
    private bool _isBeatJudged;

    public int BeatIndex { get; private set; }
    public int Cells { get; private set; }
    public bool IsArrived => Cells >= TotalCells;

    // 지금 판정할 박자의 중심까지 남은 초다. 중심이 지났으면 음수다.
    public decimal SecondsToCenter => CalculateCenter() - _elapsedSeconds;

    // 판정이 끝난 박자는 중심이 지났어도 다음 박자로 넘어가기 전까지 그대로 둔다.
    public bool IsJudgingBeat => !IsArrived && !_isBeatJudged;

    // 놓친 박자는 실패이므로 시간 경과가 결과를 낳을 수 있다.
    public BeatResult Advance(decimal seconds)
    {
        if (IsArrived)
        {
            return BeatResult.None;
        }

        _elapsedSeconds += seconds;

        while (_elapsedSeconds >= CalculateCenter() + InputHalfWindow)
        {
            if (!_isBeatJudged)
            {
                return Fail();
            }

            BeatIndex++;
            _isBeatJudged = false;
        }

        return BeatResult.None;
    }

    // 박자마다 첫 입력만 판정하고, 첫 입력 범위가 열리기 전의 입력은 받지 않는다.
    public BeatResult Press()
    {
        decimal center = CalculateCenter();
        bool isInWindow = Math.Abs(_elapsedSeconds - center) <= InputHalfWindow;

        if (IsArrived || _isBeatJudged || !isInWindow)
        {
            return BeatResult.None;
        }

        _isBeatJudged = true;

        if (Math.Abs(_elapsedSeconds - center) > SuccessTolerance)
        {
            return Fail();
        }

        Cells += CellsPerSuccess;

        return IsArrived ? BeatResult.Arrived : BeatResult.Success;
    }

    private decimal CalculateCenter() => JoinSeconds + (BeatInterval * (BeatIndex + 1));

    // 구제 없이 합류부터 다시 시작한다.
    private BeatResult Fail()
    {
        _elapsedSeconds = 0m;
        _isBeatJudged = false;
        BeatIndex = 0;
        Cells = 0;

        return BeatResult.Failed;
    }
}
