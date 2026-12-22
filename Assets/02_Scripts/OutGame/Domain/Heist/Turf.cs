using System.Collections.Generic;

// 지금까지 차지한 구역을 기억하고, 다음 구역을 돈이나 힘으로 차지한다.
public class Turf
{
    private readonly IReadOnlyList<StageSpec> _stages;

    public int StageIndex { get; private set; }
    public StageSpec Current => _stages[StageIndex];

    private bool HasNext => StageIndex < _stages.Count - 1;

    public Turf(IReadOnlyList<StageSpec> stages)
    {
        _stages = stages;
    }

    public void Restore(int stageIndex) => StageIndex = stageIndex;

    public HeistFailure Buy(HeistPurse purse)
    {
        if (!HasNext)
        {
            return HeistFailure.MaxReached;
        }

        if (!purse.TryPay(new Money(_stages[StageIndex + 1].ExpandCost)))
        {
            return HeistFailure.NotEnoughMoney;
        }

        StageIndex++;

        return HeistFailure.None;
    }

    // 잃는 개미가 물고 있던 짐은 없어지지 않고 바닥 돈이 된다.
    public HeistFailure Seize(AntCrew crew, HeistPurse purse)
    {
        HeistFailure failure = CheckSeize(crew);

        if (failure == HeistFailure.None)
        {
            purse.DropToGround(new Money(crew.Lose(_stages[StageIndex + 1].SeizeAntCount)));
            StageIndex++;
        }

        return failure;
    }

    public HeistFailure CheckSeize(AntCrew crew)
    {
        if (!HasNext)
        {
            return HeistFailure.MaxReached;
        }

        return crew.CountExpendable() < _stages[StageIndex + 1].SeizeAntCount
            ? HeistFailure.NotEnoughAnts
            : HeistFailure.None;
    }
}
