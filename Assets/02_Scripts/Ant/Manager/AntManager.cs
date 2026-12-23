using System;
using System.Collections.Generic;

// 개미 무리의 지금 모습과 갈 곳을 알려 준다.
public class AntManager
{
    private readonly AntCrew _crew;

    public CrewStats Stats { get; }
    public IReadOnlyList<ColonyAnt> Ants => _crew.Ants;
    public IReadOnlyList<ColonyAnt> HoleQueue => _crew.HoleQueue;

    // 통째로 든 장물이 첫 구멍을 지나는 중이다.
    public bool IsHoleBlocked => _crew.IsHoleBlocked;

    // 달의 마지막 박자 동안 달을 들지 않는 개미가 멈춰 달을 본다. 박자를 입력받는 화면이 정한다.
    public bool IsCrewWatching
    {
        get => _crew.IsWatching;
        set => _crew.IsWatching = value;
    }

    public LootAura Aura => _crew.Aura;

    public AntManager(AntCrew crew, CrewStats stats)
    {
        _crew = crew;
        Stats = stats;
    }

    // 화면이 오는 개미를 미리 보낼 때도 엔진과 같은 순서로 고른다.
    public Loot FindBiteTarget(ColonyAnt ant, Predicate<Loot> hasRoom) => _crew.FindBiteTarget(ant, hasRoom);

    public bool UsesSecondHole(Loot loot) => Stats.UsesSecondHole(loot.Kind);
}
