using System.Collections.Generic;
using UnityEngine;

// 새 놀이 화면에서 판을 시작하고 엔진의 장물과 개미를 그대로 보여 준다.
public class HeistScreen : MonoBehaviour
{
    private const int GoneCrumbs = 16;

    [SerializeField] private ShopPanel _shopPanel;
    [SerializeField] private LootBiteView _sugarPrefab;
    [SerializeField] private HeistAntView _antPrefab;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private Transform[] _spots; // 배열 순서대로 채운다

    private readonly List<LootBiteView> _lootViews = new();
    private readonly List<HeistAntView> _antViews = new();
    private HeistGame _game;

    private void Update()
    {
        _game.Advance(Time.deltaTime);
    }

    // 상점이 이번 프레임에 놓은 장물과 산 개미까지 보여 준다.
    // 새로 놓인 장물을 개미보다 먼저 만들고, 없어진 장물은 마지막 조각을 문 개미를 처리한 뒤 치운다.
    private void LateUpdate()
    {
        SpawnNewLoots(true);
        SyncAnts();
        _lootViews.ForEach(view => view.ApplyBites());
        RemoveGoneLoots();
        _coins.Follow(Time.deltaTime, CalculateArrivingAmount());
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    public void Begin(HeistPriceTable prices)
    {
        _game = new HeistGame(prices, new System.Random());
        _shopPanel.Begin(_game, prices);
        _coins.Begin(_game);
        gameObject.SetActive(true);

        // 판이 시작될 때 이미 놓여 있는 장물은 떨어뜨리지 않는다.
        SpawnNewLoots(false);
    }

    private void SpawnNewLoots(bool isDropping)
    {
        foreach (Loot loot in _game.Loots)
        {
            if (FindView(loot) != null)
            {
                continue;
            }

            Transform spot = FindFreeSpot();
            LootBiteView view = Instantiate(_sugarPrefab, spot.position, Quaternion.identity, transform);
            view.Show(loot, spot);
            _lootViews.Add(view);

            if (isDropping)
            {
                view.Drop();
            }
            else
            {
                view.Rest();
            }
        }
    }

    private void RemoveGoneLoots()
    {
        for (int i = _lootViews.Count - 1; i >= 0; i--)
        {
            LootBiteView view = _lootViews[i];

            if (view.Loot.RemainingPieces > 0)
            {
                continue;
            }

            _crumbs.Burst(view.Center, view.transform.position.y, GoneCrumbs);
            _antViews.ForEach(ant => LeaveIfAt(ant, view));
            _lootViews.RemoveAt(i);
            Destroy(view.gameObject);
        }
    }

    private decimal CalculateArrivingAmount()
    {
        decimal amount = _hole.ArrivingAmount;

        foreach (HeistAntView view in _antViews)
        {
            amount += view.ArrivingAmount;
        }

        return amount;
    }

    private static void LeaveIfAt(HeistAntView ant, LootBiteView loot)
    {
        if (ant.Spot == loot)
        {
            ant.LeaveSpot();
        }
    }

    private void SyncAnts()
    {
        while (_antViews.Count < _game.Ants.Count)
        {
            HeistAntView view = Instantiate(_antPrefab, transform);
            view.Begin(_game.Ants[_antViews.Count], _crumbs, _hole);
            _antViews.Add(view);
        }

        foreach (HeistAntView view in _antViews)
        {
            view.ObserveState();
            ChooseSpot(view);
            view.Follow(Time.deltaTime, CalculateQueueIndex(view.Ant) + _hole.QueueShift);
        }
    }

    // 깨무는 개미는 엔진이 정한 장물로, 돌아오는 개미는 엔진이 고를 것으로 보이는 장물로 보낸다.
    private void ChooseSpot(HeistAntView view)
    {
        ColonyAnt ant = view.Ant;

        if (ant.State == AntState.Biting)
        {
            view.TrySetSpot(FindView(ant.Target));
            return;
        }

        if (ant.State == AntState.Waiting)
        {
            return;
        }

        bool isReturning = ant.State == AntState.Returning && !view.IsDropping;

        if (isReturning && (view.Spot == null || view.Spot.Loot.RemainingPieces == 0))
        {
            ClaimExpectedSpot(view);
        }
    }

    // 엔진처럼 뒤쪽 장물부터 본다. 같은 종류면 먼저 놓인 것이 앞선다.
    private void ClaimExpectedSpot(HeistAntView view)
    {
        for (LootKind kind = _game.UnlockedLoot; kind >= LootKind.Sugar; kind--)
        {
            foreach (Loot loot in _game.Loots)
            {
                bool isCandidate = loot.Kind == kind && !loot.IsBeingLifted && loot.RemainingPieces > 0;

                if (isCandidate && view.TrySetSpot(FindView(loot)))
                {
                    return;
                }
            }
        }

        // 기다리는 개미는 줄의 맨 뒤 칸부터 하나씩 차지해 서로도, 짐을 문 줄과도 포개지지 않는다.
        int antIndex = _antViews.IndexOf(view) % HoleView.QueueCapacity;
        view.HeadTo(_hole.FindQueuePoint(HoleView.QueueCapacity - 1 - antIndex));
    }

    // 나르는 개미는 줄 끝에 먼저 닿을 순서대로 선다.
    private int CalculateQueueIndex(ColonyAnt ant)
    {
        int index = 0;

        foreach (ColonyAnt queued in _game.HoleQueue)
        {
            if (queued == ant)
            {
                return index;
            }

            index++;
        }

        bool isListedBefore = true;

        foreach (ColonyAnt other in _game.Ants)
        {
            isListedBefore &= other != ant;
            double gap = other.RemainingSeconds - ant.RemainingSeconds;

            if (other.State == AntState.Carrying && other != ant && (gap < 0d || (gap == 0d && isListedBefore)))
            {
                index++;
            }
        }

        return index;
    }

    private LootBiteView FindView(Loot loot)
    {
        foreach (LootBiteView view in _lootViews)
        {
            if (view.Loot == loot)
            {
                return view;
            }
        }

        return null;
    }

    private Transform FindFreeSpot()
    {
        foreach (Transform spot in _spots)
        {
            bool isTaken = false;

            foreach (LootBiteView view in _lootViews)
            {
                isTaken |= view.Spot == spot && view.Loot.RemainingPieces > 0;
            }

            if (!isTaken)
            {
                return spot;
            }
        }

        throw new System.InvalidOperationException("엔진의 장물이 놓을 자리보다 많다.");
    }
}
