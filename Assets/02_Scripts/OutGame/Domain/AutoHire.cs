// 수박 단계부터 2초에 최대 한 번 방침 비율대로 운반개미나 장수개미를 영입하고, 일시정지 선택을 기억한다.
public class AutoHire
{
    public const int UnlockStageIndex = 2;
    private const decimal IntervalSeconds = 2m;

    // 수익과 돌파는 다섯 번 가운데 네 번을 주력 종류로 뽑아 80 대 20을 맞춘다.
    private const int RatioCycleLength = 5;
    private const int MainKindCount = 4;

    // 돈이 모자란 동안에는 간격이 찬 채로 기다려, 잔액이 차면 바로 영입한다.
    private decimal _timer;

    // 지금 방침으로 바뀐 뒤 영입한 횟수다.
    private int _hiredCount;

    public bool IsPaused { get; private set; }

    public static bool IsUnlocked(int stageIndex) => stageIndex >= UnlockStageIndex;

    public AntKind GetNextKind(HirePolicy policy)
    {
        bool isMainTurn = _hiredCount % RatioCycleLength < MainKindCount;

        return policy switch
        {
            HirePolicy.Profit => isMainTurn ? AntKind.Carrier : AntKind.Soldier,
            HirePolicy.Breakthrough => isMainTurn ? AntKind.Soldier : AntKind.Carrier,
            _ => _hiredCount % 2 == 0 ? AntKind.Carrier : AntKind.Soldier,
        };
    }

    // 방침이 바뀌면 새 방침의 순서를 처음부터 센다. 바꾼 직후 다음 영입이 새 방침의 주력 종류가 되게 하기 위해서다.
    public void RestartRatio() => _hiredCount = 0;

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

        if (_timer < IntervalSeconds
            || organization.Hire(GetNextKind(organization.Segments.Policy), out recruitment) != CommandFailure.None)
        {
            return false;
        }

        _timer = 0m;
        _hiredCount++;
        return true;
    }
}
