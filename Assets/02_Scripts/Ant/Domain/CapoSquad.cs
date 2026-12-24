using System.Collections.Generic;

// 간부 한 마리와 그가 이끄는 조원, 조가 함께 뜯을 장물을 묶는다.
public class CapoSquad
{
    private readonly List<ColonyAnt> _members = new();

    // 1부터다. 화면의 조 색과 저장이 이 번호를 쓴다.
    public int Number { get; }
    public ColonyAnt Capo { get; }
    public IReadOnlyList<ColonyAnt> Members => _members;

    // 조가 함께 뜯기로 한 장물이다. 고르기 전에는 null이다.
    public Loot Loot { get; private set; }

    // 지휘 카드로 간부의 호령을 받는 동안이다. 조가 모두 빨리 깨문다.
    public bool IsCommanded { get; internal set; }

    public CapoSquad(int number, ColonyAnt capo)
    {
        Number = number;
        Capo = capo;
        capo.Join(this);
    }

    internal void Enlist(ColonyAnt ant)
    {
        _members.Add(ant);
        ant.Join(this);
    }

    // 간부가 고르면 따른다. 고른 장물이 없어졌으면 먼저 닿은 조원이 대신 고른다.
    internal void Choose(ColonyAnt ant, Loot loot)
    {
        if (ant == Capo || Loot == null || !Loot.CanBeBitten || Loot.RemainingPieces == 0)
        {
            Loot = loot;
        }
    }

    // 한 조의 힘은 정해져 있어, 조원이 한 마리씩 내고 남은 몫을 간부가 낸다.
    public int CalculateCapoShare(int squadStrength) => squadStrength - _members.Count;
}
