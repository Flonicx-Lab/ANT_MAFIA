using System.Collections.Generic;

// 지금까지 차지한 구역을 기억하고, 다음 구역을 차지한다.
public class Turf
{
    private readonly IReadOnlyList<StageSpec> _stages;

    public int StageIndex { get; private set; }
    public StageSpec Current => _stages[StageIndex];

    // 다 차지했으면 null이다.
    public StageSpec Next => StageIndex < _stages.Count - 1 ? _stages[StageIndex + 1] : null;

    public Turf(IReadOnlyList<StageSpec> stages)
    {
        _stages = stages;
    }

    internal void Restore(int stageIndex) => StageIndex = stageIndex;

    internal HeistFailure Buy(HeistPurse purse)
    {
        if (Next == null)
        {
            return HeistFailure.MaxReached;
        }

        if (!purse.TryPay(new Money(Next.ExpandCost)))
        {
            return HeistFailure.NotEnoughMoney;
        }

        Take();

        return HeistFailure.None;
    }

    // 총공격에서 이겼을 때 바로 부른다.
    internal void Take() => StageIndex++;
}
