// 구역을 돈으로 사거나 주인과 싸워 넓힌다.
public class ZoneManager
{
    private readonly Turf _turf;
    private readonly LiftYard _lifts;
    private readonly HeistPurse _purse;
    private readonly HeistEnding _ending;

    public int StageIndex => _turf.StageIndex;
    public TurfWar War { get; }

    public ZoneManager(Turf turf, TurfWar war, LiftYard lifts, HeistPurse purse, HeistEnding ending)
    {
        _turf = turf;
        War = war;
        _lifts = lifts;
        _purse = purse;
        _ending = ending;
    }

    // 싸우는 동안에는 받지 않는다. 돈을 내고 싸움도 이기면 두 구역을 넘어간다.
    public HeistFailure ExpandStage()
    {
        if (_ending.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        return War.IsFighting ? HeistFailure.Fighting : _turf.Buy(_purse);
    }

    public HeistFailure CheckAttack()
    {
        return _ending.IsFinished ? HeistFailure.RunFinished : War.CheckStart();
    }

    // 돈을 내지 않고 싸워서 넓힌다. 들던 장물은 모두 내려놓는다. 개미가 물고 있던 짐의 값은 바닥 돈이 된다.
    public HeistFailure AttackOwner()
    {
        HeistFailure failure = CheckAttack();

        if (failure == HeistFailure.None)
        {
            _lifts.PutDownAll();
            _purse.DropToGround(new Money(War.Start()));
        }

        return failure;
    }
}
