// 수박 단계부터 2초에 최대 한 번 운반개미와 장수개미를 번갈아 영입하고, 일시정지 선택을 기억한다.
public class AutoHire
{
    public const int UnlockStageIndex = 2;
    private const decimal IntervalSeconds = 2m;

    // 돈이 모자란 동안에는 간격이 찬 채로 기다려, 잔액이 차면 바로 영입한다.
    private decimal _timer;

    public bool IsPaused { get; private set; }
    public AntKind NextKind { get; private set; } = AntKind.Carrier;

    public static bool IsUnlocked(int stageIndex) => stageIndex >= UnlockStageIndex;

    // 일시정지를 풀면 간격을 처음부터 잰다. 푸는 순간 바로 돈이 빠지지 않게 하기 위해서다.
    public void TogglePause()
    {
        IsPaused = !IsPaused;
        _timer = 0m;
    }

    // 결제는 Organization.Hire 한 번뿐이라, 같은 프레임에 직접 영입이 겹쳐도 한 투하에 두 번 빠지지 않는다.
    public bool TryAdvance(Organization organization, decimal seconds, out Recruitment recruitment)
    {
        recruitment = default;

        if (IsPaused || !IsUnlocked(organization.StageIndex))
        {
            return false;
        }

        if (_timer < IntervalSeconds)
        {
            _timer += seconds;
        }

        if (_timer < IntervalSeconds || organization.Hire(NextKind, out recruitment) != CommandFailure.None)
        {
            return false;
        }

        _timer = 0m;
        NextKind = NextKind == AntKind.Carrier ? AntKind.Soldier : AntKind.Carrier;
        return true;
    }
}
