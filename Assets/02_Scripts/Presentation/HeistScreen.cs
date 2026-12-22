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
    [SerializeField] private ZoneView _zone;
    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private Transform[] _spots; // 배열 순서대로 채운다
    [SerializeField] private HeistSaver _saver;
    [SerializeField] private GameObject _saveFailureNotice;
    [SerializeField] private LootMarkPointer _markPointer;

    private readonly List<LootBiteView> _lootViews = new();
    private readonly List<HeistAntView> _antViews = new();
    private HeistGame _game;
    private HeistPriceTable _prices;

    private void OnEnable()
    {
        _saver.StatusChanged += OnSaverStatusChanged;
    }

    private void Update()
    {
        LootBiteView pressed = _markPointer.FindPressed(_lootViews);

        if (pressed != null)
        {
            _game.ToggleMark(pressed.Loot);
        }

        _game.Advance(Time.deltaTime);
    }

    // 상점이 이번 프레임에 놓은 장물과 산 개미까지 보여 준다.
    // 새로 놓인 장물을 개미보다 먼저 만들고, 없어진 장물은 마지막 조각을 문 개미를 처리한 뒤 치운다.
    private void LateUpdate()
    {
        SpawnNewLoots(true);
        _lootViews.ForEach(view => view.Lift.Follow());
        SyncAnts();
        _lootViews.ForEach(view => view.ApplyBites());
        _lootViews.ForEach(FollowMark);
        RemoveGoneLoots();
        _coins.Follow(Time.deltaTime, CalculateArrivingAmount());
    }

    private void OnDisable()
    {
        _saver.StatusChanged -= OnSaverStatusChanged;
    }

    // 저장하지 않는 새 판이다. 로그인 없는 플레이 확인이 부른다.
    public void Begin(HeistPriceTable prices) => Open(new HeistGame(prices, new System.Random()), prices, true);

    // 저장된 진행이 있으면 이어서 열고, 없으면(null) 새 판을 연다. 둘 다 서버에 저장한다.
    public void Begin(GameConfig config, HeistSnapshot snapshot, HeistProgressRepository repository)
    {
        HeistPriceTable prices = config.HeistPrices;
        System.Random random = new();
        HeistGame game = snapshot == null
            ? new HeistGame(prices, random)
            : HeistGame.Restore(prices, random, snapshot);
        Open(game, prices, snapshot == null);
        _saver.Begin(repository, game, config.Version);

        if (snapshot != null)
        {
            SpreadAnts();
        }
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    private void Open(HeistGame game, HeistPriceTable prices, bool isNewRun)
    {
        _game = game;
        _prices = prices;
        _shopPanel.Begin(game, prices);
        _coins.Begin(game, isNewRun);
        gameObject.SetActive(true);
        _zone.Begin(_game, prices);

        // 판이 시작될 때 이미 놓여 있는 장물은 떨어뜨리지 않는다.
        SpawnNewLoots(false);
    }

    // 이어 연 판의 개미는 구멍에서 나오는 모습 없이, 엔진의 남은 시간만큼 길을 이미 걸은 자리에 둔다.
    private void SpreadAnts()
    {
        SyncAnts();

        for (int i = 0; i < _antViews.Count; i++)
        {
            _antViews[i].SkipAhead(1f - ((i + 1f) / _antViews.Count));
        }
    }

    private void OnSaverStatusChanged()
    {
        // 다시 보내는 동안에는 그대로 두어 글이 깜빡이지 않게 한다.
        if (_saver.Status != SaveStatus.Saving)
        {
            _saveFailureNotice.SetActive(_saver.Status == SaveStatus.Failed);
        }
    }

    private void SpawnNewLoots(bool isDropping)
    {
        foreach (Loot loot in _game.Loots)
        {
            if (FindView(loot) != null)
            {
                continue;
            }

            Vector3 position = _spots[loot.SpotIndex].position;
            LootBiteView view = Instantiate(_sugarPrefab, position, Quaternion.identity, transform);
            view.Show(loot, _prices.Loots[(int)loot.Kind].Pieces, _hole);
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

            _antViews.ForEach(ant => LeaveIfAt(ant, view));
            _lootViews.RemoveAt(i);

            // 통째로 든 장물은 통로를 마저 떨어진 뒤 통로가 치운다.
            if (view.Loot.IsBeingLifted)
            {
                _hole.DropLoot(view.Lift, view.ShownPieces * _prices.Loots[(int)view.Loot.Kind].PiecePrice);
                continue;
            }

            _crumbs.Burst(view.Center, view.transform.position.y, GoneCrumbs);
            Destroy(view.gameObject);
        }
    }

    // 지구는 직접 드는 때가 따로 있어 빛나지 않는다.
    private void FollowMark(LootBiteView view)
    {
        bool isLiftable = view.Loot.Kind != LootKind.Earth && _game.CanLift(view.Loot);
        view.Mark.Follow(Time.deltaTime, isLiftable);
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

        if (ant.State == AntState.Lifting)
        {
            view.JoinLift(FindView(ant.LiftedLoot).Lift);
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
}
