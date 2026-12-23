using System.Collections.Generic;
using UnityEngine;

// 엔진의 개미마다 화면을 하나씩 띄우고, 저마다 갈 자리를 골라 준다.
public class AntStage
{
    private const float TrainedGrowth = 0.08f; // 훈련할 때마다 몸이 커져 산 티가 난다

    private readonly HeistManager _heist;
    private readonly AntTraffic _traffic;
    private readonly AntStageParts _parts;
    private readonly LootStage _loots;
    private readonly System.Predicate<Loot> _hasFreeSlot;

    private IReadOnlyList<HeistAntView> Ants => _traffic.Ants;

    public AntStage(HeistManager heist, AntTraffic traffic, AntStageParts parts)
    {
        _heist = heist;
        _traffic = traffic;
        _parts = parts;
        _loots = parts.Loots;
        _hasFreeSlot = loot => _loots.Find(loot).HasFreeSlot;
    }

    public void Sync()
    {
        foreach (ColonyAnt ant in _heist.Ant.Ants)
        {
            if (_traffic.HasView(ant))
            {
                continue;
            }

            HeistAntView view = Object.Instantiate(_parts.Prefabs[(int)ant.Kind], _parts.Parent);
            view.Begin(ant, _parts.Crumbs, _traffic);
            view.Fight = _parts.Zone.Fight;
            _traffic.Add(view);
        }

        _traffic.Shape(_loots.Views);

        foreach (HeistAntView view in Ants)
        {
            view.Gear.Wear(_heist.Shop.Market);
            view.TrainedRatio = 1f + (TrainedGrowth * _heist.Shop.Levels.CountTrainings(view.Ant.Kind));
            view.ObserveState();
            ChooseSpot(view);
            view.Watched = FindWatched();
            view.Follow(Time.deltaTime);
        }

        _traffic.Separate(Time.deltaTime);

        foreach (HeistAntView view in Ants)
        {
            view.Present(Time.deltaTime);
        }
    }

    // 이어 연 판의 개미는 구멍에서 나오는 모습 없이, 엔진의 남은 시간만큼 길을 이미 걸은 자리에 둔다.
    public void Spread()
    {
        Sync();

        for (int i = 0; i < Ants.Count; i++)
        {
            Ants[i].SkipAhead(1f - ((i + 1f) / Ants.Count));
        }
    }

    // 달의 마지막 박자에는 달을, 달이 들어간 뒤에는 구멍을 모두 바라본다.
    private Vector2? FindWatched()
    {
        if (_heist.IsFinished)
        {
            return _traffic.FirstHole.transform.position;
        }

        Loot moon = _heist.Lift.BeatLoot;

        return _heist.Ant.IsCrewWatching && moon != null ? _loots.Find(moon).RemainingCenter : null;
    }

    // 깨무는 개미는 엔진이 정한 장물로, 돌아오는 개미는 엔진이 고를 것으로 보이는 장물로 보낸다.
    private void ChooseSpot(HeistAntView view)
    {
        ColonyAnt ant = view.Ant;

        if (ant.State == AntState.Biting)
        {
            view.TrySetSpot(_loots.Find(ant.Target));
            return;
        }

        if (ant.State == AntState.Lifting)
        {
            view.JoinLift(_loots.Find(ant.LiftedLoot).Lift);
            return;
        }

        // 부르지 않은 개미가 들려 가는 달이나 아직 다리가 닿지 않은 달의 자리에 남아 하늘에 떠 있지 않게 한다.
        bool isTooEarly = ant.Kind == ColonyAntKind.Winged && view.Spot != null && !view.Spot.Loot.IsReachable;

        if (view.Spot != null && (view.Spot.Loot.IsBeingLifted || isTooEarly))
        {
            view.LeaveSpot();
        }

        bool hasNoSpot = view.Spot == null || view.Spot.Loot.RemainingPieces == 0;

        if (ant.State == AntState.Waiting && hasNoSpot)
        {
            view.WaitByHole();
        }
        else if (ant.State == AntState.Returning && !view.IsDropping && hasNoSpot)
        {
            ClaimExpectedSpot(view);
        }
    }

    private void ClaimExpectedSpot(HeistAntView view)
    {
        Loot loot = _heist.Ant.FindBiteTarget(view.Ant, _hasFreeSlot);

        if (loot != null)
        {
            view.TrySetSpot(_loots.Find(loot));
            return;
        }

        view.WaitByHole();
    }
}
