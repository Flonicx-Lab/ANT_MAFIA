// 구역에 놓인 장물 하나의 남은 조각과 붙은 개미, 들기 진행이다.
public class Loot
{
    public LootKind Kind { get; }

    // 놓는 자리 번호다. 작을수록 구멍에서 가깝다.
    public int SpotIndex { get; }
    public int RemainingPieces { get; private set; }
    public int BiterCount { get; private set; }
    public double LiftableSeconds { get; private set; }
    public double LiftRemainingSeconds { get; private set; }
    public bool IsBeingLifted { get; private set; }

    public Loot(LootKind kind, int pieces, int spotIndex)
    {
        Kind = kind;
        SpotIndex = spotIndex;
        RemainingPieces = pieces;
    }

    public void AddBiter() => BiterCount++;

    public void RemoveBiter() => BiterCount--;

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
