// 개미 종류 하나의 운반량과 근력을 담는다.
public readonly struct AntKindRule
{
    public decimal Load { get; }
    public decimal Strength { get; }

    public AntKindRule(decimal load, decimal strength)
    {
        Load = load;
        Strength = strength;
    }
}
