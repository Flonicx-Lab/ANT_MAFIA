using System;

// 개미 한 마리의 상태와 문 짐, 진화를 담는다.
public class ColonyAnt
{
    private readonly int[] _carryCountsByLoot = new int[(int)LootKind.Moon];
    private LootKind _cargoKind;

    public ColonyAntKind Kind { get; }
    public AntState State { get; private set; }
    public AntEvolution Evolution { get; private set; }
    public double RemainingSeconds { get; private set; }
    public Loot Target { get; private set; }
    public Loot LiftedLoot { get; private set; }

    // 마지막으로 깨문 장물의 놓는 자리다. 기다리는 개미가 어디쯤 있는지 가늠한다.
    public int LastSpotIndex { get; private set; }
    public decimal CargoAmount { get; private set; }
    public int CargoPieces { get; private set; }

    // 마지막으로 내려놓은 짐에 웃돈까지 붙은 값이다. 화면은 이 값으로 동전을 만든다.
    public decimal PaidAmount { get; private set; }

    // 문 짐을 구멍이 아니라 미끄럼틀 위 끝에 내려놓으러 간다.
    public bool IsBoundForSlide { get; private set; }

    // 장물을 떠나며 꿀을 밟았다. 다음 장물을 깨물 때까지 빠르게 걷는다.
    public bool IsHoneyed { get; private set; }

    public ColonyAnt(ColonyAntKind kind, double walkSeconds)
    {
        Kind = kind;
        RemainingSeconds = walkSeconds;
    }

    public HeistAntSnapshot CreateSnapshot()
    {
        return new HeistAntSnapshot
        {
            Kind = Kind,
            Evolution = Evolution,
            CarryCounts = (int[])_carryCountsByLoot.Clone()
        };
    }

    public void Restore(HeistAntSnapshot snapshot)
    {
        Evolution = snapshot.Evolution;

        for (int i = 0; i < Math.Min(_carryCountsByLoot.Length, snapshot.CarryCounts.Count); i++)
        {
            _carryCountsByLoot[i] = snapshot.CarryCounts[i];
        }
    }

    // 이번에 남은 시간이 다 됐으면 참이다.
    public bool Elapse(double seconds)
    {
        RemainingSeconds -= seconds;

        return RemainingSeconds <= 0d;
    }

    public void Wait()
    {
        ReleaseTarget();
        State = AntState.Waiting;
    }

    public void StepOnHoney() => IsHoneyed = true;

    public void Bite(Loot loot, double seconds)
    {
        IsHoneyed = false;
        Target = loot;
        LastSpotIndex = loot.SpotIndex;
        loot.AddBiter();
        State = AntState.Biting;
        RemainingSeconds = seconds;
    }

    // 개미가 문 짐을 미끄럼틀로 보낼지는 물자마자 정한다. 나르는 도중에 미끄럼틀을 사도 바뀌지 않는다.
    public void HeadForSlide() => IsBoundForSlide = true;

    public void Carry(int pieces, decimal cargoAmount, double walkSeconds)
    {
        IsBoundForSlide = false;
        _cargoKind = Target.Kind;
        ReleaseTarget();
        CargoPieces = pieces;
        CargoAmount = cargoAmount;
        State = AntState.Carrying;
        RemainingSeconds = walkSeconds;
    }

    public void Queue() => State = AntState.Queuing;

    // 달과 특수한 물건은 진화를 만들지 않고, 한 번 진화한 개미는 다시 바뀌지 않는다.
    public decimal Deliver(int carriesToEvolve, decimal priceRatio = 1m)
    {
        PaidAmount = CargoAmount * priceRatio;
        CargoAmount = 0m;
        CargoPieces = 0;
        int lootIndex = (int)_cargoKind;
        bool canEvolve = Evolution == AntEvolution.None && _cargoKind < LootKind.Moon;

        if (canEvolve && ++_carryCountsByLoot[lootIndex] >= carriesToEvolve)
        {
            Evolution = (AntEvolution)(lootIndex + 1);
        }

        return PaidAmount;
    }

    public void Return(double walkSeconds)
    {
        LiftedLoot = null;
        State = AntState.Returning;
        RemainingSeconds = walkSeconds;
    }

    public void Lift(Loot loot, double seconds)
    {
        ReleaseTarget();
        LiftedLoot = loot;
        State = AntState.Lifting;
        RemainingSeconds = seconds;
    }

    private void ReleaseTarget()
    {
        Target?.RemoveBiter();
        Target = null;
    }
}
