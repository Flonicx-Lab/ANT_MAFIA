// 번호로 구분되는 개미 한 조를 나타낸다.
public class Squad
{
    public int Id { get; }
    public AntKind Kind { get; }
    public AntGrade Grade { get; }

    public Squad(int id, AntKind kind, AntGrade grade)
    {
        Id = id;
        Kind = kind;
        Grade = grade;
    }
}
