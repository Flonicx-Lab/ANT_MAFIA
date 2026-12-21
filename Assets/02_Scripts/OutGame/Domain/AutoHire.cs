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

    // 방침이 바뀌면 새 방침의 순서를 처음부터 세므로, 마지막으로 영입한 때의 방침을 함께 기억한다.
    private HirePolicy _hiredPolicy;
    private int _hiredCount;

    public bool IsPaused { get; private set; }

    public static bool IsUnlocked(int stageIndex) => stageIndex >= UnlockStageIndex;

    public AntKind GetNextKind(HirePolicy policy)
    {
        int hiredCount = CountHired(policy);
        bool isMainTurn = hiredCount % RatioCycleLength < MainKindCount;

        return policy switch
        {
            HirePolicy.Profit => isMainTurn ? AntKind.Carrier : AntKind.Soldier,
            HirePolicy.Breakthrough => isMainTurn ? AntKind.Soldier : AntKind.Carrier,
            _ => hiredCount % 2 == 0 ? AntKind.Carrier : AntKind.Soldier,
        };
    }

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

        HirePolicy policy = organization.Segments.Policy;

        if (_timer < IntervalSeconds
            || organization.Hire(GetNextKind(policy), out recruitment) != CommandFailure.None)
        {
            return false;
        }

        _timer = 0m;
        _hiredCount = CountHired(policy) + 1;
        _hiredPolicy = policy;
        return true;
    }

    private int CountHired(HirePolicy policy) => policy == _hiredPolicy ? _hiredCount : 0;
}
