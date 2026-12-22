using UnityEngine;

// 가게 옆 아지트의 자리들을 엔진과 맞추고, 직원을 사고 심부름꾼이 놓을 장물을 고르게 한다.
public class HideoutView : MonoBehaviour
{
    private const string RestingText = "쉬기";

    [SerializeField] private Camera _camera;
    [SerializeField] private HideoutTipView _tip;

    [Header("자리")]
    [SerializeField] private HideoutSpotView _desk;
    [SerializeField] private HideoutSpotView _errandSpot;
    [SerializeField] private HideoutSpotView _bossSpot;
    [SerializeField] private HideoutSpotView _rackSpot;
    [SerializeField] private HideoutSpotView _safeSpot;
    [SerializeField] private HideoutSpotView _shelfSpot;

    [Header("자리에 놓이는 것")]
    [SerializeField] private StaffView _errand;
    [SerializeField] private StaffView _boss;
    [SerializeField] private GearRackView _rack;
    [SerializeField] private SafeView _safe;
    [SerializeField] private TrophyShelfView _shelf;

    [Header("직원 사기와 장물 고르기")]
    [SerializeField] private ClickArea _errandArea;
    [SerializeField] private ClickArea _bossArea;
    [SerializeField] private Transform _errandTop; // 값표와 풍선이 붙는 곳이다
    [SerializeField] private Transform _bossTop;
    [SerializeField] private PriceTagView _errandTag;
    [SerializeField] private PriceTagView _bossTag;
    [SerializeField] private GameObject _orderNote; // 벽에 꽂은 주문서다
    [SerializeField] private SpriteRenderer _orderIcon;
    [SerializeField] private GameObject _restingMark;
    [SerializeField] private Sprite[] _orderIcons; // LootKind 순서다

    private HeistGame _game;
    private HeistPriceTable _prices;

    private void OnEnable()
    {
        _errandArea.Pressed += OnErrandAreaPressed;
        _bossArea.Pressed += OnBossAreaPressed;
        _errandTag.Pressed += OnErrandTagPressed;
        _bossTag.Pressed += OnBossTagPressed;
    }

    private void OnDisable()
    {
        _errandArea.Pressed -= OnErrandAreaPressed;
        _bossArea.Pressed -= OnBossAreaPressed;
        _errandTag.Pressed -= OnErrandTagPressed;
        _bossTag.Pressed -= OnBossTagPressed;
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _errand.Begin(game.ErrandPlacedCount);
        _boss.Begin(game.AutoLiftCount);
        _rack.Begin(game);
        _safe.Begin(game, prices);
        _shelf.Begin(game);
        _errandSpot.Begin(HasStaff(HeistPurchase.Errand));
        _bossSpot.Begin(HasStaff(HeistPurchase.Boss));
        _desk.Begin(_errandSpot.IsFilled || _bossSpot.IsFilled);
        _rackSpot.Begin(_rack.HasGear);
        _safeSpot.Begin(HasEverCollected());
        _shelfSpot.Begin(_shelf.HasTrophy);
        ShowOffers();
    }

    // 엔진과 화면이 이번 프레임을 마친 뒤 부른다.
    public void Follow(float deltaSeconds)
    {
        _errandSpot.Follow(HasStaff(HeistPurchase.Errand));
        _bossSpot.Follow(HasStaff(HeistPurchase.Boss));
        _desk.Follow(_errandSpot.IsFilled || _bossSpot.IsFilled);

        if (_errandSpot.IsFilled)
        {
            _errand.Follow(_game.ErrandPlacedCount, deltaSeconds);
        }

        if (_bossSpot.IsFilled)
        {
            _boss.Follow(_game.AutoLiftCount, deltaSeconds);
        }

        _rack.Follow(deltaSeconds);
        _rackSpot.Follow(_rack.HasGear);
        _safeSpot.Follow(_game.Balance.Amount > 0m);
        _safe.Follow(deltaSeconds);
        _shelf.Follow(deltaSeconds);
        _shelfSpot.Follow(_shelf.HasTrophy);
        ShowOffers();
        ShowTip();
    }

    private void OnErrandAreaPressed()
    {
        if (!HasStaff(HeistPurchase.Errand))
        {
            _game.Buy(HeistPurchase.Errand);
            return;
        }

        if (!_game.IsFinished)
        {
            _game.SelectNextErrandLoot();
        }
    }

    private void OnBossAreaPressed()
    {
        _game.Buy(HeistPurchase.Boss);
    }

    private void OnErrandTagPressed()
    {
        _game.Buy(HeistPurchase.Errand);
    }

    private void OnBossTagPressed()
    {
        _game.Buy(HeistPurchase.Boss);
    }

    private bool HasStaff(HeistPurchase staff) => _game.Levels.GetCount(staff) > 0;

    // 돈을 다 쓴 채 저장했어도, 처음 돈을 주운 뒤에만 살 수 있는 것이 있으면 주운 적이 있다.
    private bool HasEverCollected()
    {
        return _game.Balance.Amount > 0m || _game.StageIndex > 0
            || _game.Ants.Count > _prices.Tuning.StartingWorkerCount || HasBoughtUpgrade();
    }

    private bool HasBoughtUpgrade()
    {
        foreach (HeistPurchase purchase in _prices.Purchases.Keys)
        {
            if (HasStaff(purchase))
            {
                return true;
            }
        }

        return false;
    }

    private void ShowOffers()
    {
        ShowTag(_errandTag, HeistPurchase.Errand, _errandTop);
        ShowTag(_bossTag, HeistPurchase.Boss, _bossTop);
        LootKind? order = _game.ErrandLoot;
        _orderNote.SetActive(_errandSpot.IsFilled);
        _restingMark.SetActive(order == null);
        _orderIcon.enabled = order.HasValue;

        if (order.HasValue)
        {
            _orderIcon.sprite = _orderIcons[(int)order.Value];
        }
    }

    private void ShowTag(PriceTagView tag, HeistPurchase staff, Transform top)
    {
        if (_game.IsFinished || _game.Levels.CheckOffer(staff, _game.StageIndex) != HeistFailure.None)
        {
            tag.Hide();
            return;
        }

        Money cost = _game.Levels.GetCost(staff);
        tag.Show(cost.Amount, _game.CanPay(cost), _camera.WorldToScreenPoint(top.position));
    }

    private void ShowTip()
    {
        string text = null;
        Transform target = null;

        if (!_game.IsFinished)
        {
            text = FindTip(out target);
        }

        _tip.Show(text, target == null ? Vector2.zero : (Vector2)target.position);
    }

    private string FindTip(out Transform target)
    {
        if (_tip.IsPointing(_errandArea))
        {
            target = _errandTop;
            return DescribeStaff(HeistPurchase.Errand);
        }

        if (_tip.IsPointing(_bossArea))
        {
            target = _bossTop;
            return DescribeStaff(HeistPurchase.Boss);
        }

        return _rack.FindTip(_tip, out target);
    }

    private string DescribeStaff(HeistPurchase staff)
    {
        if (_game.Levels.CheckOffer(staff, _game.StageIndex) == HeistFailure.NotUnlocked)
        {
            return ShopRowContent.DescribeStageLock(_prices.Purchases[staff].StageIndex);
        }

        string job = AntGuide.DescribeJob(staff, _prices.Tuning);

        if (staff == HeistPurchase.Errand && HasStaff(staff))
        {
            string order = _game.ErrandLoot.HasValue ? LootShopRow.FindName(_game.ErrandLoot.Value) : RestingText;
            job += _game.IsPlacingClosed
                ? $"\n{LootShopRow.PlacingClosedText}"
                : $"\n지금은 {order}. 누르면 바뀐다";
        }

        return HideoutTipView.Compose(AntGuide.FindName(staff), job);
    }
}
