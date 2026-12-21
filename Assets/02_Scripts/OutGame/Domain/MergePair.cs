// 합성에 묶인 두 조와 결과 등급을 담는다.
public readonly struct MergePair
{
    public int FirstSquadId { get; }
    public int SecondSquadId { get; }
    public AntKind Kind { get; }
    public AntGrade CurrentGrade { get; }
    public AntGrade ResultGrade => CurrentGrade + 1;

    public MergePair(int firstSquadId, int secondSquadId, AntKind kind, AntGrade currentGrade)
    {
        FirstSquadId = firstSquadId;
        SecondSquadId = secondSquadId;
        Kind = kind;
        CurrentGrade = currentGrade;
    }

    public bool Matches(int firstSquadId, int secondSquadId)
    {
        return (FirstSquadId == firstSquadId && SecondSquadId == secondSquadId)
            || (FirstSquadId == secondSquadId && SecondSquadId == firstSquadId);
    }
}
