using System;

// 번호로 구분되는 개미 한 조와 성숙 상태를 나타낸다.
public class Squad
{
    private decimal _remainingGrowthSeconds;

    public int Id { get; }
    public AntKind Kind { get; }
    public AntGrade Grade { get; }
    public bool IsMature => _remainingGrowthSeconds <= 0m;

    public Squad(int id, AntKind kind, AntGrade grade, decimal remainingGrowthSeconds = 0m)
    {
        Id = id;
        Kind = kind;
        Grade = grade;
        _remainingGrowthSeconds = Math.Max(0m, remainingGrowthSeconds);
    }

    // 성숙 시계를 진행하고 이번에 성숙했으면 참을 돌려준다.
    public bool AdvanceGrowth(decimal seconds)
    {
        if (IsMature || seconds <= 0m)
        {
            return false;
        }

        _remainingGrowthSeconds = Math.Max(0m, _remainingGrowthSeconds - seconds);

        return IsMature;
    }
}
