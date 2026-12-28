// 장물과 달을 통째로 드는 일과 그 박자를 맡는다.
public class LiftManager
{
    private readonly HeistWorld _world;

    // 화면은 이 횟수가 늘면 직원을 움직인다. 저장하지 않는다.
    public int AutoLiftCount => _world.Lifts.AutoLiftCount;

    // 지금 박자를 맞추는 장물이다. 없으면 null이다.
    public Loot BeatLoot => _world.Lifts.BeatLoot;

    public LiftManager(HeistWorld world)
    {
        _world = world;
    }

    // 통째로 훔친 적이 있는 종류다.
    public bool HasLifted(LootKind kind) => _world.Lifts.HasLifted(kind);

    public bool IsMoonJammed => _world.IsMoonJammed;

    public bool CanLift(Loot loot) => _world.Lifts.CanLift(loot);

    // 드러난 진짜 장물만 훔친다. 개미가 모자라면 모이는 순간 든다.
    public HeistFailure Steal(Loot loot)
    {
        if (_world.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (!loot.IsTreasure || !loot.IsKept || loot.IsBeingLifted)
        {
            return HeistFailure.NotLiftable;
        }

        loot.Mark();
        _world.Lifts.LiftIfReady(loot, _world.Turf.StageIndex);

        return HeistFailure.None;
    }

    public HeistFailure LiftMoon()
    {
        if (_world.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        Loot moon = _world.Table.Find(LootKind.Moon);

        return moon == null ? HeistFailure.NotLiftable : _world.Lifts.Start(moon, _world.Turf.Current);
    }

    // 뜯기는 달의 급소를 눌렀다. 한 조각이 크게 떨어지고, 들 수 있게 된 뒤에는 듣지 않는다.
    public bool RaidMoon() => !_world.IsFinished && _world.Cards.Skills.TryRaid(_world.Table.Find(LootKind.Moon));

    // 부르지 않으면 모든 장물이 박자 없이 옮겨진다. 박자를 입력받는 화면이 판을 열 때 부른다.
    public void RequireBeat() => _world.Lifts.RequireBeat();

    public void AdvanceBeat(bool isLastBeat) => _world.Lifts.AdvanceBeat(isLastBeat);

    public void RestartBeat() => _world.Lifts.RestartBeat();
}
