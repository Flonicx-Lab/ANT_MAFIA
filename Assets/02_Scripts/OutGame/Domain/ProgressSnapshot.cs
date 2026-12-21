using System.Collections.Generic;

// 서버에 남길 한 판의 진행 상태를 담는다.
public class ProgressSnapshot
{
    public Money Balance { get; }
    public Money Revenue { get; }
    public int HireCount { get; }
    public IReadOnlyList<Squad> Squads { get; }

    // 서버 기획표 Stages 순서의 단계 번호로 0부터 시작한다.
    public int StageIndex { get; }

    // 고른 카드다. 카드 기록이 없는 옛 저장은 비어 있다.
    public IReadOnlyList<Card> Cards { get; }

    // 강화 기록이 없는 옛 저장은 산 강화가 없는 상태, 곧 지휘력 0단계와 지휘 범위 1단계다.
    public int CommandPowerLevel { get; }
    public int CommandRangeLevel { get; }

    // 자동차와 지구의 구간 진행이다. 구간 기록이 없는 옛 저장은 시작 전이다.
    public SegmentReward Segments { get; }

    // 결산에 보일 값이다. 기록이 없는 옛 저장은 지금 조 수와 0번이다.
    public int PeakSquadCount { get; }
    public int MaturityCount { get; }

    // 마지막 단계의 본체를 팔아 판이 끝났지만 서버가 아직 기록을 확정하지 않았으면 참이다.
    public bool IsCleared { get; }

    public ProgressSnapshot(
        Money balance,
        Money revenue,
        int hireCount,
        IReadOnlyList<Squad> squads,
        int stageIndex = 0,
        IReadOnlyList<Card> cards = null,
        int commandPowerLevel = CommandLevels.StartingPowerLevel,
        int commandRangeLevel = CommandLevels.StartingRangeLevel,
        SegmentReward segments = null,
        int peakSquadCount = 0,
        int maturityCount = 0,
        bool isCleared = false)
    {
        IsCleared = isCleared;
        PeakSquadCount = peakSquadCount;
        MaturityCount = maturityCount;
        CommandPowerLevel = commandPowerLevel;
        CommandRangeLevel = commandRangeLevel;
        StageIndex = stageIndex;
        Balance = balance;
        Revenue = revenue;
        HireCount = hireCount;
        Squads = squads;
        Cards = cards ?? new List<Card>();
        Segments = segments ?? new SegmentReward();
    }
}
