using System.Collections.Generic;
using UnityEngine;

// 새 놀이 화면에서 판을 시작하고 엔진의 장물과 개미를 그대로 보여 준다.
public class HeistScreen : MonoBehaviour
{
    private const int GoneCrumbs = 16;

    [SerializeField] private ShopPanel _shopPanel;
    [SerializeField] private LootBiteView[] _lootPrefabs; // LootKind 순서다
    [SerializeField] private HeistAntView[] _antPrefabs; // ColonyAntKind 순서다
    [SerializeField] private HelperCrew _helpers;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private HoleView _hole;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private Transform[] _spots; // 제 동네가 찬 장물이 배열 순서대로 쓴다
    [SerializeField] private LootPlacement _placement;
    [SerializeField] private HeistSaver _saver;
    [SerializeField] private GameObject _saveFailureNotice;
    [SerializeField] private LootMarkPointer _markPointer;
    [SerializeField] private AntTipView _antTip;
    [SerializeField] private BeatLiftView _beat;
    [SerializeField] private RunFinisher _finisher;
    [SerializeField] private ResultPanel _result;
    [SerializeField] private SkillEffectView _effects;

    private readonly List<LootBiteView> _lootViews = new();
    private readonly List<HeistAntView> _antViews = new();
    private readonly AntTrail _trail = new();
    private System.Predicate<Loot> _hasFreeSlot;
    private int _idleIndex; // 설 장물이 없는 개미가 다음에 받을 무리의 자리다
    private HeistGame _game;
    private HeistPriceTable _prices;

    private void Awake()
    {
        _hasFreeSlot = loot => FindView(loot).HasFreeSlot;
    }

    private void OnEnable()
    {
        _saver.StatusChanged += OnSaverStatusChanged;
        _saver.FinishedRunSaved += OnSaverFinishedRunSaved;
        _coins.FinalBundlePicked += OnCoinsFinalBundlePicked;
    }

    private void Update()
    {
        Press(_markPointer.FindPressed(_lootViews));
        _beat.Follow(Time.deltaTime);
        _game.Advance(Time.deltaTime);
    }

    // 상점이 이번 프레임에 놓은 장물과 산 개미까지 보여 준다.
    // 새로 놓인 장물을 개미보다 먼저 만들고, 없어진 장물은 마지막 조각을 문 개미를 처리한 뒤 치운다.
    private void LateUpdate()
    {
        SpawnNewLoots(true);
        _lootViews.ForEach(view => view.Lift.Follow());
        SyncAnts();
        _helpers.Follow(Time.deltaTime);
        _lootViews.ForEach(view => view.ApplyBites());
        _lootViews.ForEach(FollowMark);
        RemoveGoneLoots();
        _coins.Follow(Time.deltaTime, CalculateArrivingAmount());
        _antTip.Follow(_antViews, _helpers);
        _effects.Follow(Time.deltaTime, _antViews);
        _beat.Draw(_game.BeatLoot == null ? null : FindView(_game.BeatLoot));
    }

    private void OnDisable()
    {
        _saver.StatusChanged -= OnSaverStatusChanged;
        _saver.FinishedRunSaved -= OnSaverFinishedRunSaved;
        _coins.FinalBundlePicked -= OnCoinsFinalBundlePicked;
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
        // 끝난 판은 저장하지 않는다. 기록이 확정되며 지워진 진행을 늦은 저장이 다시 만든다.
        if (!game.IsFinished)
        {
            _saver.Begin(repository, game, config.Version);
        }

        if (snapshot != null)
        {
            SpreadAnts();
        }

        // 끝난 판은 마지막 저장이 이미 서버에 있어 바로 기록을 확정한다.
        if (game.IsFinished)
        {
            _finisher.Finish();
            ShowResult();
        }
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    private void Open(HeistGame game, HeistPriceTable prices, bool isNewRun)
    {
        _game = game;
        _prices = prices;
        game.RequireBeat();
        _beat.Begin(game);
        _shopPanel.Begin(game, prices);
        _coins.Begin(game, isNewRun);
        _hole.Avoid(_lootViews);
        gameObject.SetActive(true);
        _zone.Begin(_game, prices);
        _helpers.Begin(game);
        _antTip.Begin(prices.Tuning);
        _effects.Begin(game, FindView, _hole.transform);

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

    private void OnSaverFinishedRunSaved() => _finisher.Finish();

    private void OnCoinsFinalBundlePicked() => ShowResult();

    // 상점은 결산보다 앞에 그려지므로 함께 치운다.
    private void ShowResult()
    {
        _shopPanel.gameObject.SetActive(false);
        _result.Show(_game.Ants);
    }

    // 박자를 맞추는 장물은 누르는 것이 박자다. 달은 깃발 없이 바로 든다.
    private void Press(LootBiteView pressed)
    {
        if (pressed == null)
        {
            return;
        }

        if (pressed.Loot == _game.BeatLoot)
        {
            _beat.Press();
        }
        else if (pressed.Loot.Kind == LootKind.Moon)
        {
            _game.LiftMoon();
        }
        else
        {
            _game.ToggleMark(pressed.Loot);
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

            LootBiteView view = Instantiate(_lootPrefabs[(int)loot.Kind], transform);
            view.Show(loot, _prices.Loots[(int)loot.Kind], _hole);
            view.transform.position = _placement.Find(view, _spots, _lootViews, _zone);
            _lootViews.Add(view);
            _hole.Avoid(_lootViews);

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
            _hole.Avoid(_lootViews);

            // 통째로 든 장물은 통로를 마저 떨어진 뒤 통로가 치운다.
            if (view.Loot.IsBeingLifted)
            {
                _hole.DropLoot(view.Lift, view.ShownPieces * _prices.Loots[(int)view.Loot.Kind].PiecePrice);
                continue;
            }

            _crumbs.Burst(view.Center, view.transform.position.y, GoneCrumbs, view.CrumbColor);
            Destroy(view.gameObject);
        }
    }

    private void FollowMark(LootBiteView view) => view.Mark.Follow(Time.deltaTime, _game.CanLift(view.Loot));

    private decimal CalculateArrivingAmount()
    {
        decimal amount = _hole.ArrivingAmount + _helpers.ArrivingAmount;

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
            ColonyAnt ant = _game.Ants[_antViews.Count];
            HeistAntView view = Instantiate(_antPrefabs[(int)ant.Kind], transform);
            view.Begin(ant, _crumbs, _hole);
            view.UseTrail(_trail, _antViews.Count);
            view.UseHelpers(_helpers);
            _antViews.Add(view);
        }

        _trail.Shape(_hole.FindQueuePoint(0), _lootViews, _antViews);

        _idleIndex = CountLoaded() + _hole.QueueShift;

        foreach (HeistAntView view in _antViews)
        {
            view.ObserveState();
            ChooseSpot(view);
            view.Follow(Time.deltaTime, CalculateQueueIndex(view.Ant) + _hole.QueueShift);
        }

        _trail.Separate(_antViews, Time.deltaTime);
        _antViews.ForEach(view => view.Present(Time.deltaTime));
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

        bool hasNoSpot = view.Spot == null || view.Spot.Loot.RemainingPieces == 0;

        if (ant.State == AntState.Waiting && hasNoSpot)
        {
            view.HeadTo(_idleIndex++);
        }
        else if (ant.State == AntState.Returning && !view.IsDropping && hasNoSpot)
        {
            ClaimExpectedSpot(view);
        }
    }

    private int CountLoaded()
    {
        int count = 0;

        foreach (ColonyAnt ant in _game.Ants)
        {
            count += ant.State is AntState.Carrying or AntState.Queuing ? 1 : 0;
        }

        return count;
    }

    private void ClaimExpectedSpot(HeistAntView view)
    {
        Loot loot = _game.FindBiteTarget(view.Ant.Kind, _hasFreeSlot);

        if (loot != null)
        {
            view.TrySetSpot(FindView(loot));
            return;
        }

        // 기다리는 개미는 짐을 문 무리 바로 뒤에 선다.
        view.HeadTo(_idleIndex++);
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
