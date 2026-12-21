// 자동차 단계부터 10초에 최대 한 번 합성 상한 안의 후보 한 쌍을 고르고, 상한을 기억한다.
public class AutoMerge
{
    public const int UnlockStageIndex = 3;
    private const decimal IntervalSeconds = 10m;

    // 후보가 없는 동안에는 간격이 찬 채로 기다려, 후보가 생기면 바로 고른다.
    private decimal _timer;

    public AntGrade MaxResultGrade { get; private set; } = AntGrade.Legendary;

    public static bool IsUnlocked(int stageIndex) => stageIndex >= UnlockStageIndex;

    public void ToggleMaxResultGrade()
    {
        MaxResultGrade = MaxResultGrade == AntGrade.Legendary ? AntGrade.Rare : AntGrade.Legendary;
    }

    // 고른 쌍의 예약은 부른 쪽이 한다. 수동 예약과 같은 대기열에 넣기 위해서다.
    public bool TryAdvance(Organization organization, decimal seconds, out MergePair pair)
    {
        pair = default;

        if (!IsUnlocked(organization.StageIndex))
        {
            return false;
        }

        if (_timer < IntervalSeconds)
        {
            _timer += seconds;
        }

        if (_timer < IntervalSeconds || !organization.TryFindMergeCandidate(MaxResultGrade, out pair))
        {
            return false;
        }

        _timer = 0m;
        return true;
    }
}
