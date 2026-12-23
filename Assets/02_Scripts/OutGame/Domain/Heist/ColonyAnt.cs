using System;
using System.Linq;

// 개미 한 마리의 상태와 문 짐, 진화, 계급을 담는다.
public class ColonyAnt
{
    public const double BruisedPace = 0.5d;
    private const int CapoFightStrength = 6;
    private const int SoldierFightStrength = 4;
    private const int WingedFightStrength = 3;

    private readonly int[] _carryCountsByLoot = new int[(int)LootKind.Moon];
    private LootKind _cargoKind;

    public ColonyAntKind Kind { get; }
    public AntState State { get; private set; }
    public AntEvolution Evolution { get; private set; }

    // 일개미 여러 마리가 합쳐진 간부다.
    public bool IsCapo { get; private set; }

    // 이 개미가 합쳐져 사라진 간부다. 그렇게 사라진 개미만 있고 나머지는 null이다.
    public ColonyAnt Leader { get; private set; }

    // 지금까지 나른 횟수다. 진화한 뒤에는 세지 않는다.
    public int CarryCount => _carryCountsByLoot.Sum();
    public double RemainingSeconds { get; private set; }
    public Loot Target { get; private set; }
    public Loot LiftedLoot { get; private set; }

    // 마지막으로 깨문 장물의 놓는 자리다. 기다리는 개미가 어디쯤 있는지 가늠한다.
    public int LastSpotIndex { get; private set; }
    public decimal CargoAmount { get; private set; }
    public int CargoPieces { get; private set; }

    // 마지막으로 내려놓은 짐에 웃돈까지 붙은 값이다. 화면은 이 값으로 동전을 만든다.
    public decimal PaidAmount { get; private set; }

    // 문 짐을 가까운 두 번째 구멍에 넣으러 간다.
    public bool IsBoundForSecondHole { get; private set; }

    // 배낭에 먼저 실어 둔 한 입이다. 한 입을 더 물면 문 짐에 합친다.
    public int BagPieces { get; private set; }
    public decimal BagAmount { get; private set; }

    // 물고 있거나 배낭에 실은 짐의 값이다.
    public decimal LoadAmount => CargoAmount + BagAmount;

    // 구멍까지 물고 걷는 짐에 난 행운이다. 저장하지 않아 이어 연 판에서는 보통 조각으로 보인다.
    public BiteLuck Luck { get; private set; }

    // 장물을 떠나며 꿀을 밟았다. 다음 장물을 깨물 때까지 빠르게 걷는다.
    public bool IsHoneyed { get; private set; }

    // 몸이 아직 장물에 닿지 않아 깨무는 시간이 흐르지 않는다. 다리를 오르는 화면이 정한다.
    public bool IsOutOfReach { get; set; }

    // 총공격에서 져 눈에 멍이 들었다. 저장하지 않는다.
    public bool IsBruised { get; private set; }

    // 걷고 깨무는 빠르기에 곱한다.
    public double WorkPace => IsBruised ? BruisedPace : 1d;

    // 총공격에 보태는 처음 힘이다. 장수 훈련이 더하는 힘은 CrewStats가 센다.
    public int FightStrength
    {
        get
        {
            if (IsCapo)
            {
                return CapoFightStrength;
            }

            return Kind switch
            {
                ColonyAntKind.Soldier => SoldierFightStrength,
                ColonyAntKind.Winged => WingedFightStrength,
                _ => 1
            };
        }
    }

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
            IsCapo = IsCapo,
            CarryCounts = (int[])_carryCountsByLoot.Clone()
        };
    }

    public void Restore(HeistAntSnapshot snapshot)
    {
        Evolution = snapshot.Evolution;
        IsCapo = snapshot.IsCapo;

        for (int i = 0; i < Math.Min(_carryCountsByLoot.Length, snapshot.CarryCounts.Count); i++)
        {
            _carryCountsByLoot[i] = snapshot.CarryCounts[i];
        }
    }

    // 뜯던 장물이 있으면 그 자리에서 바로 곁의 개미를 재촉한다.
    public void Promote()
    {
        IsCapo = true;
        Target?.AddCapo();
    }

    public void Follow(ColonyAnt leader) => Leader = leader;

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
        IsOutOfReach = false;
        Target = loot;
        LastSpotIndex = loot.SpotIndex;
        loot.AddBiter();

        if (IsCapo)
        {
            loot.AddCapo();
        }

        State = AntState.Biting;
        RemainingSeconds = seconds;
    }

    // 붙은 자리에서 한 입을 더 문다.
    public void Chew(double seconds) => RemainingSeconds = seconds;

    // 개미가 문 짐을 어느 구멍으로 보낼지는 물자마자 정한다. 나르는 도중에 두 번째 구멍을 사도 바뀌지 않는다.
    public void HeadForSecondHole() => IsBoundForSecondHole = true;

    // 장물 곁에 선 채로 한 입을 배낭에 싣는다.
    public void FillBag(int pieces, decimal amount)
    {
        _cargoKind = Target.Kind;
        BagPieces = pieces;
        BagAmount = amount;
    }

    public void Carry(int pieces, decimal cargoAmount, double walkSeconds)
    {
        IsBoundForSecondHole = false;
        Luck = BiteLuck.None;
        _cargoKind = Target?.Kind ?? _cargoKind; // 더 물 장물이 없어 배낭만 나르면 실을 때의 종류다
        ReleaseTarget();
        CargoPieces = pieces + BagPieces;
        CargoAmount = cargoAmount + BagAmount;
        EmptyBag();
        State = AntState.Carrying;
        RemainingSeconds = walkSeconds;
    }

    public void Mark(BiteLuck luck) => Luck = luck;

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

    // 하던 일을 놓고 싸우러 간다. 물고 있던 짐의 값을 돌려주고, 나른 것으로는 세지 않는다.
    public decimal Fight()
    {
        ReleaseTarget();
        LiftedLoot = null;
        decimal dropped = LoadAmount;
        EmptyBag();
        CargoAmount = 0m;
        CargoPieces = 0;
        IsHoneyed = false;
        State = AntState.Fighting;

        return dropped;
    }

    public void Bruise() => IsBruised = true;

    public void Heal() => IsBruised = false;

    private void EmptyBag()
    {
        BagPieces = 0;
        BagAmount = 0m;
    }

    private void ReleaseTarget()
    {
        Target?.RemoveBiter();

        if (IsCapo)
        {
            Target?.RemoveCapo();
        }

        Target = null;
    }
}
