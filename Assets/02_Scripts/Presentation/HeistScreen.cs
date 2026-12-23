using System.Collections.Generic;
using UnityEngine;

// 새 놀이 화면에서 판을 시작하고 엔진의 장물과 개미를 그대로 보여 준다.
public class HeistScreen : MonoBehaviour
{
    private const int GoneCrumbs = 16;
    private const float TrainedGrowth = 0.08f; // 훈련할 때마다 몸이 커져 산 티가 난다

    [SerializeField] private ShopPanel _shopPanel;
    [SerializeField] private GameObject _priceTags; // 값표는 스스로 다시 켜지므로 묶음째 끈다
    [SerializeField] private LootBiteView[] _lootPrefabs; // LootKind 순서다
    [SerializeField] private HeistAntView[] _antPrefabs; // ColonyAntKind 순서다
    [SerializeField] private HelperCrew _helpers;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private GroundDustView _dust;
    [SerializeField] private HoleView _hole;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private Transform[] _spots; // 제 동네가 찬 장물이 배열 순서대로 쓴다
    [SerializeField] private LootPlacement _placement;
    [SerializeField] private HeistSaver _saver;
    [SerializeField] private GameObject _saveFailureNotice;
    [SerializeField] private LootMarkPointer _markPointer;
    [SerializeField] private AntTipView _antTip;
    [SerializeField] private MapGoodsView _goods;
    [SerializeField] private HoneyRoadView _honeyRoad;
    [SerializeField] private BeatLiftView _beat;
    [SerializeField] private WeakSpotView _weakSpot;
    [SerializeField] private RunFinisher _finisher;
    [SerializeField] private ResultPanel _result;
    [SerializeField] private HideoutView _hideout;
    [SerializeField] private SkillEffectView _effects;
    [SerializeField] private CardFlow _cards;
    [SerializeField] private PauseMenu _pause;
    [SerializeField] private MoonBridgeView _moonBridge;
    [SerializeField] private CapoMergeView _capoMerge;
    [SerializeField] private StealCallView _stealCall;
    [SerializeField] private UpgradeCallView _upgradeCall;
    [SerializeField] private OwnerCryView _ownerCry;
    [SerializeField] private LootAuraView _aura;
    [SerializeField] private LiftTrailView _liftTrail;
    [SerializeField] private MoneyCurtainView _curtain;

    private readonly List<LootBiteView> _lootViews = new();
    private AntTraffic _traffic;
    private System.Predicate<Loot> _hasFreeSlot;
    private HeistGame _game;
    private HeistPriceTable _prices;

    private IReadOnlyList<HeistAntView> Ants => _traffic.Ants;

    private bool IsStopped => _pause.IsOpen || _cards.IsChoosing;

    private void Awake()
    {
        _hasFreeSlot = loot => FindView(loot).HasFreeSlot;
    }

    private void OnEnable()
    {
        _saver.StatusChanged += OnSaverStatusChanged;
        _saver.FinishedRunSaved += OnSaverFinishedRunSaved;
        _coins.MoonPaid += OnCoinsMoonPaid;
    }

    private void Update()
    {
        // 장물을 누르던 손이 멈춘 동안 지정을 바꾸지 않게 한다.
        if (IsStopped)
        {
            return;
        }

        Press(_markPointer.FindPressed(_lootViews));
        _beat.Follow(Time.deltaTime);
        _game.Advance(Time.deltaTime);
    }

    // 상점이 이번 프레임에 놓은 장물과 산 개미까지 보여 준다.
    // 새로 놓인 장물을 개미보다 먼저 만들고, 없어진 장물은 마지막 조각을 문 개미를 처리한 뒤 치운다.
    private void LateUpdate()
    {
        // 카드가 게임을 멈추고 푸는 일도 창을 닫은 뒤로 미뤄, 둘이 멈춤을 서로 풀지 않게 한다.
        if (_pause.IsOpen)
        {
            return;
        }

        _goods.ShowBought();
        _cards.Follow();

        // 카드를 고르는 동안에는 개미, 동전, 연출이 모두 멈춘다.
        if (_cards.IsChoosing)
        {
            return;
        }

        SpawnNewLoots(true);
        _lootViews.ForEach(view => view.Lift.Follow(_game.Stats.FitsHole(view.Loot.Kind)));
        SyncAnts();
        _capoMerge.Follow(Time.deltaTime);
        _moonBridge.Follow(Time.deltaTime);
        FollowMapGoods();
        _helpers.Follow(Time.deltaTime);
        _lootViews.ForEach(view => view.ApplyBites());
        _lootViews.ForEach(FollowMark);
        _ownerCry.Follow(_lootViews, Time.deltaTime);
        RemoveGoneLoots();
        _aura.Follow(_lootViews, Time.deltaTime);
        _liftTrail.Follow(_lootViews, Time.deltaTime);
        LootBiteView beatLoot = _game.BeatLoot == null ? null : FindView(_game.BeatLoot);
        _stealCall.Follow(_lootViews, _beat.IsCueing ? beatLoot : null);
        LootBiteView pressable = _stealCall.Target != null ? _stealCall.Target : beatLoot;
        _zone.KeepPressable(pressable);
        _upgradeCall.Follow(pressable != null);
        _coins.Follow(Time.deltaTime, CalculateArrivingAmount());
        _antTip.Follow(Ants, _helpers, _lootViews);
        _hideout.Follow(Time.deltaTime);
        _effects.Follow(Time.deltaTime, Ants);
        _beat.Draw(beatLoot, Time.deltaTime);
        _weakSpot.Follow(_game, _lootViews, Time.deltaTime);
    }

    private void OnDisable()
    {
        _saver.StatusChanged -= OnSaverStatusChanged;
        _saver.FinishedRunSaved -= OnSaverFinishedRunSaved;
        _coins.MoonPaid -= OnCoinsMoonPaid;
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
            ShowResult(0f);
        }
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    private void Open(HeistGame game, HeistPriceTable prices, bool isNewRun)
    {
        _game = game;
        _prices = prices;
        _traffic = new AntTraffic(game, _hole, _goods, _helpers);
        game.RequireBeat();
        _beat.Begin(game);
        _shopPanel.Begin(game, prices);
        _coins.Begin(game, isNewRun);
        AvoidLoots();
        gameObject.SetActive(true);
        SoundPlayer.Instance.BeginRun(game.StageIndex);
        _zone.Begin(_game, prices);
        _ownerCry.Begin(game);
        _stealCall.Begin(game, _beat);
        _aura.Begin(game, prices.Tuning);
        _upgradeCall.Begin(game);
        _helpers.Begin(game);
        _antTip.Begin(game, prices.Tuning);
        _hideout.Begin(game, prices);
        _effects.Begin(game, FindView, _hole.transform);
        _cards.Begin(game);
        _capoMerge.Clear();

        // 판이 시작될 때 이미 놓여 있는 장물은 떨어뜨리지 않는다.
        SpawnNewLoots(false);
    }

    // 이어 연 판의 개미는 구멍에서 나오는 모습 없이, 엔진의 남은 시간만큼 길을 이미 걸은 자리에 둔다.
    private void SpreadAnts()
    {
        SyncAnts();

        for (int i = 0; i < Ants.Count; i++)
        {
            Ants[i].SkipAhead(1f - ((i + 1f) / Ants.Count));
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

    // 돈이 터지기 시작하면 멈춤 창이 그 위에 열리지 않게 먼저 치운다.
    private void OnCoinsMoonPaid()
    {
        _pause.gameObject.SetActive(false);
        _curtain.Burst(() => ShowResult(MoneyCurtainView.SweepSeconds));
    }

    // 상점, 가격표, 카드 칸, 멈춤 단추, 개미 설명은 결산보다 앞에 그려지므로 함께 치운다. 저장 실패 알림은 남긴다.
    private void ShowResult(float stampDelaySeconds)
    {
        _shopPanel.gameObject.SetActive(false);
        _priceTags.SetActive(false);
        _cards.HideSlots();
        _pause.gameObject.SetActive(false);
        _antTip.enabled = false;
        _result.Show(_game.Ants, stampDelaySeconds);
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
            _game.Steal(pressed.Loot);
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
            loot.StandAt(view.transform.position.x, view.transform.position.y);
            _lootViews.Add(view);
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

    private void OnLootLanded(LootBiteView view)
    {
        _dust.ShowLanding(view.transform.position, view.WholeSize.x);
        _traffic.Startle(view.transform.position);
    }

    // 이어 연 판의 다리는 이미 다 이어져 있다.
    private void HangMoon(LootBiteView moon, bool isBuilt)
    {
        _moonBridge.Begin(moon.transform.position, isBuilt);
        moon.HangOver(_moonBridge);
        _traffic.OpenBridge(_moonBridge);
        moon.Rest();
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

            LeaveAll(view);
            _lootViews.RemoveAt(i);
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
                view.Lock.BreakOpen(_dust, _coins);
                continue;
            }

            _crumbs.Burst(view.Center, view.transform.position.y, GoneCrumbs, view.CrumbColor);
            Destroy(view.gameObject);
        }
    }

    // 눌러서 훔칠 수 있는 것만 빛난다. 저절로 드는 장물까지 빛나면 어느 것을 누를지 모른다.
    private void FollowMark(LootBiteView view)
    {
        bool isPressable = view.Loot.IsTreasure || view.Loot.Kind == LootKind.Moon;
        view.Mark.Follow(Time.deltaTime, isPressable && !_game.IsFinished && _game.CanLift(view.Loot));
    }

    // 구멍에 놓였지만 아직 동전이 되지 않은 돈이다.
    private decimal CalculateArrivingAmount()
    {
        decimal amount = _hole.FallingAmount + _hole.SinkingAmount + _helpers.ArrivingAmount;

        if (_goods.SecondHole != null)
        {
            amount += _goods.SecondHole.SinkingAmount;
        }

        foreach (HeistAntView view in Ants)
        {
            amount += view.ArrivingAmount;
        }

        return amount;
    }

    private void LeaveAll(LootBiteView loot)
    {
        foreach (HeistAntView ant in Ants)
        {
            if (ant.Spot == loot)
            {
                ant.LeaveSpot();
            }
        }
    }

    // 어느 구멍의 무리도 장물 자리를 덮지 않는다.
    private void AvoidLoots()
    {
        _hole.Places.Avoid(_lootViews);
        _goods.Avoid(_lootViews);
    }

    private void FollowMapGoods()
    {
        if (_game.Market.GetCount(ShopItem.HoneyRoad) > 0)
        {
            _traffic.HoleTrail.Pack();
            _traffic.FarTrail.Pack();
            _honeyRoad.Follow(_traffic, _lootViews, Time.deltaTime);
        }
    }

    private void SyncAnts()
    {
        foreach (ColonyAnt ant in _game.Ants)
        {
            if (_traffic.HasView(ant))
            {
                continue;
            }

            HeistAntView view = Instantiate(_antPrefabs[(int)ant.Kind], transform);
            view.Begin(ant, _crumbs, _traffic);
            view.Fight = _zone.Fight;
            _traffic.Add(view);
        }

        for (HeistAntView lost = _traffic.TakeLost(); lost != null; lost = _traffic.TakeLost())
        {
            _capoMerge.Join(lost, _traffic.FindView(lost.Ant.Leader));
        }

        _traffic.Shape(_lootViews);

        foreach (HeistAntView view in Ants)
        {
            view.Gear.Wear(_game.Market);
            view.TrainedRatio = 1f + (TrainedGrowth * _game.Levels.CountTrainings(view.Ant.Kind));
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

    // 달의 마지막 박자에는 달을, 달이 들어간 뒤에는 구멍을 모두 바라본다.
    private Vector2? FindWatched()
    {
        if (_game.IsFinished)
        {
            return _hole.transform.position;
        }

        return _game.IsCrewWatching && _game.BeatLoot != null ? FindView(_game.BeatLoot).RemainingCenter : null;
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
        Loot loot = _game.FindBiteTarget(view.Ant.Kind, _hasFreeSlot);

        if (loot != null)
        {
            view.TrySetSpot(FindView(loot));
            return;
        }

        view.WaitByHole();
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
