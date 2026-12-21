// 조 하나를 영입한 결과를 담는다.
public readonly struct Recruitment
{
    public int SquadId { get; }
    public Money Cost { get; }

    public Recruitment(int squadId, Money cost)
    {
        SquadId = squadId;
        Cost = cost;
    }
}
