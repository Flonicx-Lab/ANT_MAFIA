// 구역을 돈으로 사거나 주인과 싸워 넓힌다.
public class ZoneManager
{
    private readonly HeistWorld _world;

    public int StageIndex => _world.Turf.StageIndex;
    public TurfWar War => _world.War;

    // 지금 다음 구역에 내야 하는 상납금이다.
    public Money Toll => _world.Turf.CalculateToll(TollRatio);

    private decimal TollRatio => _world.Cards.Loadout.TollRatio;

    public ZoneManager(HeistWorld world)
    {
        _world = world;
    }

    // 싸우는 동안에는 받지 않는다. 돈을 내고 싸움도 이기면 두 구역을 넘어간다.
    public HeistFailure ExpandStage()
    {
        if (_world.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        return War.IsFighting ? HeistFailure.Fighting : _world.Turf.Buy(_world.Purse, TollRatio);
    }

    public HeistFailure CheckAttack()
    {
        return _world.IsFinished ? HeistFailure.RunFinished : War.CheckStart();
    }

    // 돈을 내지 않고 싸워서 넓힌다. 들던 장물은 모두 내려놓는다. 개미가 물고 있던 짐의 값은 바닥 돈이 된다.
    public HeistFailure AttackOwner()
    {
        HeistFailure failure = CheckAttack();

        if (failure == HeistFailure.None)
        {
            _world.Lifts.PutDownAll();
            _world.Purse.DropToGround(new Money(War.Start()));
        }

        return failure;
    }
}
