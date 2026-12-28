using System.Collections.Generic;
using UnityEngine;

// 놀이 화면에서 판을 열고 닫으며, 매 프레임 화면들이 움직이는 순서를 정한다.
public class HeistScreen : MonoBehaviour
{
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
    [SerializeField] private SaveManager _saver;
    [SerializeField] private GameObject _saveFailureNotice;
    [SerializeField] private LootMarkPointer _markPointer;
    [SerializeField] private AntTipView _antTip;
    [SerializeField] private MapGoodsView _goods;
    [SerializeField] private HoneyRoadView _honeyRoad;
    [SerializeField] private BeatLiftView _beat;
    [SerializeField] private WeakSpotView _weakSpot;
    [SerializeField] private RecordManager _finisher;
    [SerializeField] private ResultPanel _result;
    [SerializeField] private HideoutView _hideout;
    [SerializeField] private SkillEffectView _effects;
    [SerializeField] private CardFlow _cards;
    [SerializeField] private PauseMenu _pause;
    [SerializeField] private MoonBridgeView _moonBridge;
    [SerializeField] private StealCallView _stealCall;
    [SerializeField] private UpgradeCallView _upgradeCall;
    [SerializeField] private ErrandCallView _errandCall;
    [SerializeField] private OwnerCryView _ownerCry;
    [SerializeField] private RecoveryCountView _recoveryCount;
    [SerializeField] private LootAuraView _aura;
    [SerializeField] private LiftTrailView _liftTrail;
    [SerializeField] private MoneyCurtainView _curtain;
    [SerializeField] private HenchmanCrewView _henchmen;
    [SerializeField] private MoonPhoto _photo;

    private AntTraffic _traffic;
    private LootStage _lootStage;
    private AntStage _antStage;
    private HeistManager _heist;

    private IReadOnlyList<HeistAntView> Ants => _traffic.Ants;
    private IReadOnlyList<LootBiteView> LootViews => _lootStage.Views;

    private bool IsStopped => _pause.IsOpen || _cards.IsChoosing;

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

        Press(_markPointer.FindPressed(LootViews));
        _beat.Follow(Time.deltaTime);
        _heist.Advance(Time.deltaTime);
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

        _lootStage.SpawnNew(true);
        _lootStage.FollowLifts();
        _antStage.Sync();
        _moonBridge.Follow(Time.deltaTime);
        FollowMapGoods();
        _helpers.Follow(Time.deltaTime);
        _henchmen.Follow(LootViews);
        _lootStage.ApplyBites();
        _lootStage.FollowMarks();
        _ownerCry.Follow(LootViews, Time.deltaTime);
        _recoveryCount.Follow();
        _lootStage.RemoveGone();
        _aura.Follow(LootViews, Time.deltaTime);
        _liftTrail.Follow(LootViews, Time.deltaTime);
        LootBiteView beatLoot = _heist.Lift.BeatLoot == null ? null : _lootStage.Find(_heist.Lift.BeatLoot);
        _stealCall.Follow(LootViews, _beat.IsCueing ? beatLoot : null);
        LootBiteView pressable = _stealCall.Target != null ? _stealCall.Target : beatLoot;
        _zone.KeepPressable(pressable);
        _upgradeCall.Follow(pressable != null);
        _errandCall.Follow(pressable != null || _upgradeCall.IsCalling);
        _coins.Follow(Time.deltaTime, CalculateArrivingAmount());
        _antTip.Follow(Ants, _helpers, LootViews);
        _hideout.Follow(Time.deltaTime);
        _effects.Follow(Time.deltaTime, Ants);
        _beat.Draw(beatLoot, Time.deltaTime);
        _weakSpot.Follow(_heist, LootViews, Time.deltaTime);
        _photo.Follow(_lootStage.Moon);
    }

    private void OnDisable()
    {
        _saver.StatusChanged -= OnSaverStatusChanged;
        _saver.FinishedRunSaved -= OnSaverFinishedRunSaved;
        _coins.MoonPaid -= OnCoinsMoonPaid;
    }

    // 저장하지 않는 새 판이다. 로그인 없는 플레이 확인이 부른다.
    public void Begin(HeistPriceTable prices) => Open(new HeistManager(prices, new System.Random()), prices, true);

    // 저장된 진행이 있으면 이어서 열고, 없으면 새 판을 연다. 둘 다 서버에 저장한다.
    public void Begin(OpenRunUseCase run)
    {
        HeistManager heist = run.Open();
        Open(heist, run.Prices, run.IsNewRun);
        // 끝난 판은 저장하지 않는다. 기록이 확정되며 지워진 진행을 늦은 저장이 다시 만든다.
        if (!heist.IsFinished)
        {
            run.StartSaving(_saver, heist);
        }

        if (!run.IsNewRun)
        {
            _antStage.Spread();
        }

        // 끝난 판은 마지막 저장이 이미 서버에 있어 바로 기록을 확정한다.
        if (heist.IsFinished)
        {
            _finisher.Finish();
            ShowResult();
        }
    }

    // 화면은 판을 시작할 때 켜지므로 켜져 있는 동안에는 판이 늘 있다.
    private void Open(HeistManager heist, HeistPriceTable prices, bool isNewRun)
    {
        _heist = heist;
        _traffic = new AntTraffic(heist, _hole, _goods, _helpers);
        CreateStages(prices);
        heist.Lift.RequireBeat();
        _beat.Begin(heist);
        _shopPanel.Begin(heist, prices);
        _coins.Begin(heist, isNewRun);
        _lootStage.AvoidLoots();
        gameObject.SetActive(true);
        SoundPlayer.Instance.BeginRun(heist.Zone.StageIndex);
        _zone.Begin(_heist, prices);
        _ownerCry.Begin(heist);
        _recoveryCount.Begin(heist);
        _stealCall.Begin(heist, _beat);
        _henchmen.Begin(heist);
        _aura.Begin(heist, prices.Tuning);
        _upgradeCall.Begin(heist);
        _errandCall.Begin(heist);
        _helpers.Begin(heist);
        _antTip.Begin(heist, prices.Tuning);
        _hideout.Begin(heist, prices);
        _effects.Begin(heist, _lootStage.Find, _hole.transform);
        _cards.Begin(heist);

        // 판이 시작될 때 이미 놓여 있는 장물은 떨어뜨리지 않는다.
        _lootStage.SpawnNew(false);
    }

    private void CreateStages(HeistPriceTable prices)
    {
        _lootStage = new LootStage(_heist, _traffic, new LootStageParts
        {
            Parent = transform,
            Prefabs = _lootPrefabs,
            Prices = prices,
            Spots = _spots,
            Placement = _placement,
            Zone = _zone,
            Goods = _goods,
            MoonBridge = _moonBridge,
            Dust = _dust,
            Crumbs = _crumbs,
            Coins = _coins,
        });
        _antStage = new AntStage(_heist, _traffic, new AntStageParts
        {
            Parent = transform,
            Prefabs = _antPrefabs,
            Loots = _lootStage,
            Crumbs = _crumbs,
            Zone = _zone,
        });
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
        _curtain.Burst(ShowResult);
    }

    // 상점, 가격표, 카드 칸, 멈춤 단추, 개미 설명은 결산보다 앞에 그려지므로 함께 치운다. 저장 실패 알림은 남긴다.
    private void ShowResult()
    {
        _shopPanel.gameObject.SetActive(false);
        _priceTags.SetActive(false);
        _cards.HideSlots();
        _pause.gameObject.SetActive(false);
        _antTip.enabled = false;
        _result.Show(_heist, _photo.Picture);
    }

    // 박자를 맞추는 장물은 누르는 것이 박자다. 달은 깃발 없이 바로 든다.
    private void Press(LootBiteView pressed)
    {
        if (pressed == null)
        {
            return;
        }

        if (pressed.Loot == _heist.Lift.BeatLoot)
        {
            _beat.Press();
        }
        else if (pressed.Loot.Kind == LootKind.Moon)
        {
            _heist.Lift.LiftMoon();
        }
        else
        {
            _heist.Lift.Steal(pressed.Loot);
        }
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

    private void FollowMapGoods()
    {
        if (_heist.Shop.Market.GetCount(ShopItem.HoneyRoad) > 0)
        {
            _traffic.HoleTrail.Pack();
            _traffic.FarTrail.Pack();
            _honeyRoad.Follow(_traffic, LootViews, Time.deltaTime);
        }
    }
}
