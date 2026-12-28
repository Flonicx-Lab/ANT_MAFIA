using System;
using System.Collections.Generic;

// 개미 무리의 지금 모습과 갈 곳을 알려 준다.
public class AntManager
{
    private readonly HeistWorld _world;

    public CrewStats Stats => _world.Stats;
    public IReadOnlyList<ColonyAnt> Ants => _world.Crew.Ants;
    public IReadOnlyList<ColonyAnt> HoleQueue => _world.Crew.HoleQueue;

    // 통째로 든 장물이 첫 구멍을 지나는 중이다.
    public bool IsHoleBlocked => _world.Crew.IsHoleBlocked;

    // 달의 마지막 박자 동안 달을 들지 않는 개미가 멈춰 달을 본다. 박자를 입력받는 화면이 정한다.
    public bool IsCrewWatching => _world.Crew.IsWatching;

    public LootAura Aura => _world.Crew.Aura;

    public AntManager(HeistWorld world)
    {
        _world = world;
    }

    // 화면이 오는 개미를 미리 보낼 때도 엔진과 같은 순서로 고른다.
    public Loot FindBiteTarget(ColonyAnt ant, Predicate<Loot> hasRoom) => _world.Crew.FindBiteTarget(ant, hasRoom);

    public void WatchMoon(bool isWatching) => _world.Crew.IsWatching = isWatching;

    // 몸이 장물에 닿기 전에는 깨무는 시간이 흐르지 않는다.
    public void SetOutOfReach(ColonyAnt ant, bool isOutOfReach) => ant.IsOutOfReach = isOutOfReach;

    public bool UsesSecondHole(Loot loot) => Stats.UsesSecondHole(loot.Kind);
}
