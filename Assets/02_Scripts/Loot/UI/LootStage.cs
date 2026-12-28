using System.Collections.Generic;
using UnityEngine;

// 엔진의 장물마다 화면을 하나씩 띄우고, 사라진 장물의 화면을 치운다.
public class LootStage
{
    private const int GoneCrumbs = 16;

    private readonly HeistManager _heist;
    private readonly AntTraffic _traffic;
    private readonly HoleView _hole;
    private readonly LootStageParts _parts;
    private readonly List<LootBiteView> _views = new();

    public IReadOnlyList<LootBiteView> Views => _views;
    public LootBiteView Moon { get; private set; } // 달이 걸리기 전과 들어간 뒤에는 없다

    public LootStage(HeistManager heist, AntTraffic traffic, LootStageParts parts)
    {
        _heist = heist;
        _traffic = traffic;
        _hole = traffic.FirstHole;
        _parts = parts;
    }

    public LootBiteView Find(Loot loot)
    {
        foreach (LootBiteView view in _views)
        {
            if (view.Loot == loot)
            {
                return view;
            }
        }

        return null;
    }

    public void SpawnNew(bool isDropping)
    {
        foreach (Loot loot in _heist.Loot.Loots)
        {
            if (Find(loot) != null)
            {
                continue;
            }

            LootBiteView view = Object.Instantiate(_parts.Prefabs[(int)loot.Kind], _parts.Parent);
            view.Show(loot, _parts.Prices.Loots[(int)loot.Kind], _hole);
            view.transform.position = _parts.Placement.Find(view, _parts.Spots, _views, _parts.Zone);
            _heist.Loot.StandAt(loot, view.transform.position.x, view.transform.position.y);
            _views.Add(view);
            AvoidLoots();

            if (loot.Kind == LootKind.Moon)
            {
                HangMoon(view, !isDropping);
            }
            else if (isDropping)
            {
                view.Drop(OnLootLanded);
            }
            else
            {
                view.Rest();
            }
        }
    }

    public void FollowLifts() => _views.ForEach(view => view.Lift.Follow(_heist.Ant.Stats.FitsHole(view.Loot.Kind)));

    public void ApplyBites()
    {
        if (Moon != null)
        {
            ReportMoonReach();
        }

        _views.ForEach(view => view.ApplyBites());
    }

    public void FollowMarks() => _views.ForEach(FollowMark);

    public void RemoveGone()
    {
        for (int i = _views.Count - 1; i >= 0; i--)
        {
            LootBiteView view = _views[i];

            if (view.Loot.RemainingPieces > 0)
            {
                continue;
            }

            LeaveAll(view);
            _views.RemoveAt(i);
            AvoidLoots();

            // 통째로 든 장물은 통로를 마저 떨어진 뒤 통로가 치운다.
            if (view.Loot.IsBeingLifted)
            {
                _hole.DropLoot(view.Lift, view.Loot.PaidAmount);
                continue;
            }

            // 열린 가방은 돈을 쏟는 모습을 마저 보여 준 뒤 스스로 없어진다.
            if (view.Lock != null)
            {
                view.Lock.BreakOpen(_parts.Dust, _parts.Coins);
                continue;
            }

            _parts.Crumbs.Burst(view.Center, view.transform.position.y, GoneCrumbs, view.CrumbColor);
            Object.Destroy(view.gameObject);
        }
    }

    // 어느 구멍의 무리도 장물 자리를 덮지 않는다.
    public void AvoidLoots()
    {
        _hole.Places.Avoid(_views);
        _parts.Goods.Avoid(_views);
    }

    private void OnLootLanded(LootBiteView view)
    {
        _parts.Dust.ShowLanding(view.transform.position, view.WholeSize.x);
        _traffic.Startle(view.transform.position);
    }

    // 이어 연 판의 다리는 이미 다 이어져 있다.
    private void HangMoon(LootBiteView moon, bool isBuilt)
    {
        _parts.MoonBridge.Begin(moon.transform.position, isBuilt);
        Moon = moon;
        ReportMoonReach();
        moon.HangOver(_parts.MoonBridge);
        _traffic.OpenBridge(_parts.MoonBridge);
        moon.Rest();
    }

    // 하늘의 달은 다리가 다 놓여야 개미가 닿는다.
    private void ReportMoonReach() => _heist.Loot.SetReachable(Moon.Loot, _parts.MoonBridge.IsComplete);

    // 눌러서 훔칠 수 있는 것만 빛난다. 저절로 드는 장물까지 빛나면 어느 것을 누를지 모른다.
    private void FollowMark(LootBiteView view)
    {
        bool isPressable = view.Loot.IsTreasure || view.Loot.Kind == LootKind.Moon;
        view.Mark.Follow(Time.deltaTime, isPressable && !_heist.IsFinished && _heist.Lift.CanLift(view.Loot));
    }

    private void LeaveAll(LootBiteView loot)
    {
        foreach (HeistAntView ant in _traffic.Ants)
        {
            if (ant.Spot == loot)
            {
                ant.LeaveSpot();
            }
        }
    }
}
