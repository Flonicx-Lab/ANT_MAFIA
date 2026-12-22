// 구역에 놓인 장물 하나의 자리와 남은 조각, 붙은 개미, 지정과 들기 진행이다.
public class Loot
{
    public LootKind Kind { get; }

    // 비어 있던 놓는 자리 가운데 가장 앞 번호다. 작을수록 구멍에서 가깝다.
    public int SpotIndex { get; }
    public bool IsGolden { get; }
    public int RemainingPieces { get; private set; }
    public int BiterCount { get; private set; }
    public double LiftableSeconds { get; private set; }
    public double LiftRemainingSeconds { get; private set; }
    public bool IsBeingLifted { get; private set; }

    // 플레이어가 들라고 지정했다. 드는 도중에 저장해도 명령이 남게 들기 시작해도 지우지 않는다.
    public bool IsMarked { get; private set; }

    public Loot(HeistLootSnapshot snapshot, int spotIndex)
    {
        Kind = snapshot.Kind;
        SpotIndex = spotIndex;
        RemainingPieces = snapshot.RemainingPieces;
        IsMarked = snapshot.IsMarked;
        IsGolden = snapshot.IsGolden;
    }

    public HeistLootSnapshot CreateSnapshot()
    {
        return new HeistLootSnapshot
        {
            Kind = Kind,
            RemainingPieces = RemainingPieces,
            IsMarked = IsMarked,
            IsGolden = IsGolden
        };
    }

    public void AddBiter() => BiterCount++;

    public void RemoveBiter() => BiterCount--;

    public void ToggleMark() => IsMarked = !IsMarked;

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

    public void StartLift(double seconds)
    {
        IsBeingLifted = true;
        LiftRemainingSeconds = seconds;
    }

    // 이번에 구멍에 들어갔으면 남아 있던 조각 수를, 아니면 0을 돌려준다.
    public int AdvanceLift(double seconds)
    {
        LiftRemainingSeconds -= seconds;

        return LiftRemainingSeconds > 0d ? 0 : TakePieces(RemainingPieces);
    }
}
