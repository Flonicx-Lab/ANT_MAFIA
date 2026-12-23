// 구역에 놓인 장물 하나의 자리와 남은 조각, 붙은 개미, 지정과 들기 진행이다.
public class Loot
{
    public LootKind Kind { get; }

    // 비어 있던 놓는 자리 가운데 가장 앞 번호다. 작을수록 구멍에서 가깝다.
    public int SpotIndex { get; }
    public bool IsGolden { get; }

    // 구역에서 플레이어가 눌러 훔칠 단 하나다.
    public bool IsTreasure { get; }
    public int RemainingPieces { get; private set; }
    public int BiterCount { get; private set; }

    // 간부가 뜯고 있어 곁의 개미가 빨라진다.
    public bool HasCapo => _capoCount > 0;
    public double LiftableSeconds { get; private set; }
    public double LiftRemainingSeconds { get; private set; }
    public double LiftSeconds { get; private set; }
    public bool IsBeingLifted { get; private set; }

    // 박자를 맞춘 만큼만 드는 시간이 흐른다.
    public bool IsBeatLift { get; private set; }

    // 이번 프레임에 드는 시간이 흐른 만큼이다. 장물과 드는 개미가 같은 값을 쓴다.
    public double StepSeconds { get; private set; }

    // 플레이어가 눌러 주기를 기다리느라 개미가 더 뜯지 않는다. 달과 드러난 진짜 장물이다.
    public bool IsKept { get; private set; }

    // 달은 다리가 닿기 전에 아무도 뜯지 못한다. 다리를 놓는 화면이 정한다.
    public bool IsReachable { get; set; } = true;

    // 구멍까지 들고 왔지만 구멍이 좁아 걸려 있다. 저장하지 않아 이어 연 판에서는 제자리에 있다.
    public bool IsJammed { get; private set; }

    // 개미가 붙어 뜯어도 되는 때다.
    public bool CanBeBitten => !IsBeingLifted && !IsJammed && !IsKept;

    // 통째로 든 값에 웃돈까지 붙은 값이다. 구멍에 들어가기 전에는 0이다.
    public decimal PaidAmount { get; private set; }

    private double _grantedSeconds;
    private int _capoCount;

    // 플레이어가 훔치라고 눌렀다. 드는 도중에 저장해도 명령이 남게 들기 시작해도 지우지 않고, 내려놓을 때만 지운다.
    public bool IsMarked { get; private set; }

    // 땅에 놓인 자리다. 화면이 정해 주기 전에는 자리 번호만큼 늘어선 것으로 본다.
    public double X { get; private set; }
    public double Y { get; private set; }

    public Loot(HeistLootSnapshot snapshot, int spotIndex)
    {
        X = spotIndex;
        Kind = snapshot.Kind;
        SpotIndex = spotIndex;
        RemainingPieces = snapshot.RemainingPieces;
        IsMarked = snapshot.IsMarked;
        IsGolden = snapshot.IsGolden;
        IsTreasure = snapshot.IsTreasure;
    }

    public HeistLootSnapshot CreateSnapshot()
    {
        return new HeistLootSnapshot
        {
            Kind = Kind,
            RemainingPieces = RemainingPieces,
            IsMarked = IsMarked,
            IsGolden = IsGolden,
            IsTreasure = IsTreasure
        };
    }

    public void StandAt(double x, double y)
    {
        X = x;
        Y = y;
    }

    public bool IsNear(Loot other, double distance)
    {
        double gapX = X - other.X;
        double gapY = Y - other.Y;

        return (gapX * gapX) + (gapY * gapY) <= distance * distance;
    }

    public void AddBiter() => BiterCount++;

    public void RemoveBiter() => BiterCount--;

    public void AddCapo() => _capoCount++;

    public void RemoveCapo() => _capoCount--;

    public void Mark() => IsMarked = true;

    public int TakePieces(int amount)
    {
        int taken = amount < RemainingPieces ? amount : RemainingPieces;
        RemainingPieces -= taken;

        return taken;
    }

    // 힘이 모자라진 순간부터는 처음부터 다시 센다.
    public void AdvanceLiftable(bool isLiftable, double seconds)
    {
        LiftableSeconds = isLiftable ? LiftableSeconds + seconds : 0d;
    }

    public void Keep() => IsKept = true;

    public void StartLift(double seconds)
    {
        IsJammed = false;
        IsBeingLifted = true;
        IsBeatLift = false;
        LiftSeconds = seconds;
        LiftRemainingSeconds = seconds;
        StepSeconds = 0d;
    }

    // 모여드는 시간만 먼저 흐르게 열어 두고, 나머지는 박자를 맞출 때마다 연다.
    public void StartBeatLift(double seconds, double leadSeconds)
    {
        StartLift(seconds);
        IsBeatLift = true;
        _grantedSeconds = leadSeconds;
    }

    // 남은 조각은 그대로다. 눌러 둔 것도 풀려, 다시 들려면 다시 눌러야 한다.
    public void PutDown()
    {
        IsJammed = false;
        IsBeingLifted = false;
        IsBeatLift = false;
        IsMarked = false;
        LiftableSeconds = 0d;
        StepSeconds = 0d;
        _grantedSeconds = 0d;
    }

    // 구멍을 넓히면 그대로 들어가고, 총공격하면 제자리로 돌아간다.
    public void Jam()
    {
        PutDown();
        IsJammed = true;
    }

    public void Grant(double seconds) => _grantedSeconds += seconds;

    public void Step(double seconds)
    {
        StepSeconds = IsBeatLift ? System.Math.Min(seconds, _grantedSeconds) : seconds;
        _grantedSeconds -= IsBeatLift ? StepSeconds : 0d;
    }

    public void Pay(decimal amount) => PaidAmount = amount;

    // 이번에 구멍에 닿았으면 참이다.
    public bool AdvanceLift()
    {
        LiftRemainingSeconds -= StepSeconds;

        return LiftRemainingSeconds <= 0d;
    }
}
