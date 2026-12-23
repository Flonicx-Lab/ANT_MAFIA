// 장물과 달을 통째로 드는 일과 그 박자를 맡는다.
public class LiftManager
{
    private readonly LiftYard _lifts;
    private readonly LootTable _table;
    private readonly Turf _turf;
    private readonly HeistCards _cards;
    private readonly HeistEnding _ending;

    // 화면은 이 횟수가 늘면 직원을 움직인다. 저장하지 않는다.
    public int AutoLiftCount => _lifts.AutoLiftCount;

    // 지금 박자를 맞추는 장물이다. 없으면 null이다.
    public Loot BeatLoot => _lifts.BeatLoot;

    public LiftManager(LiftYard lifts, LootTable table, Turf turf, HeistCards cards, HeistEnding ending)
    {
        _lifts = lifts;
        _table = table;
        _turf = turf;
        _cards = cards;
        _ending = ending;
    }

    // 통째로 훔친 적이 있는 종류다.
    public bool HasLifted(LootKind kind) => _lifts.HasLifted(kind);

    public bool CanLift(Loot loot) => _lifts.CanLift(loot);

    // 드러난 진짜 장물만 훔친다. 개미가 모자라면 모이는 순간 든다.
    public HeistFailure Steal(Loot loot)
    {
        if (_ending.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        if (!loot.IsTreasure || !loot.IsKept || loot.IsBeingLifted)
        {
            return HeistFailure.NotLiftable;
        }

        loot.Mark();
        _lifts.LiftIfReady(loot, _turf.StageIndex);

        return HeistFailure.None;
    }

    public HeistFailure LiftMoon()
    {
        if (_ending.IsFinished)
        {
            return HeistFailure.RunFinished;
        }

        Loot moon = _table.Find(LootKind.Moon);

        return moon == null ? HeistFailure.NotLiftable : _lifts.Start(moon, _turf.Current);
    }

    // 뜯기는 달의 급소를 눌렀다. 한 조각이 크게 떨어지고, 들 수 있게 된 뒤에는 듣지 않는다.
    public bool RaidMoon() => !_ending.IsFinished && _cards.Skills.TryRaid(_table.Find(LootKind.Moon));

    // 부르지 않으면 모든 장물이 박자 없이 옮겨진다. 박자를 입력받는 화면이 판을 열 때 부른다.
    public void RequireBeat() => _lifts.RequireBeat();

    public void AdvanceBeat(bool isLastBeat) => _lifts.AdvanceBeat(isLastBeat);

    public void RestartBeat() => _lifts.RestartBeat();
}
