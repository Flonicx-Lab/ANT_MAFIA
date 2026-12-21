// 도넛 단계부터 0.5초에 한 번 지휘 파동이 나갈 때를 알린다.
public class AutoCommand
{
    public const int UnlockStageIndex = 1;
    private const decimal IntervalSeconds = 0.5m;

    private decimal _timer;

    public static bool IsUnlocked(int stageIndex) => stageIndex >= UnlockStageIndex;

    public void Reset()
    {
        _timer = 0m;
    }

    // 한 프레임에 시간이 많이 흘러도 밀린 파동을 몰아서 보내지 않는다. 한 박자에 두 번 지휘되지 않게 하기 위해서다.
    public bool TryAdvance(Organization organization, decimal seconds)
    {
        if (!IsUnlocked(organization.StageIndex) || organization.IsRallied)
        {
            return false;
        }

        _timer += seconds;

        if (_timer < IntervalSeconds)
        {
            return false;
        }

        _timer %= IntervalSeconds;
        return true;
    }
}
