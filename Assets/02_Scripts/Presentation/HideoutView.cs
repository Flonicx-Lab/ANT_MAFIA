using UnityEngine;

// 가게 옆 아지트의 자리들을 엔진과 맞추고, 직원을 사고 심부름꾼이 놓을 장물을 고르게 한다.
public class HideoutView : MonoBehaviour
{
    private const string RestingText = "쉬기";
    private const decimal PercentScale = 100m;
    private const float PackedStartRatio = 0.35f; // 막 놓은 뒤의 크기다
    private const float TagRowPixels = 64f; // 720 높이 화면에서 값표 한 줄과 틈의 높이다
    private const float SafeAmountSize = 1.4f; // 바닥 돈을 줍는 글자보다 크게 띄운다

    [SerializeField] private Camera _camera;
    [SerializeField] private TipBubbleView _tip;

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
    [SerializeField] private PickupAmountView _amounts;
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
    [SerializeField] private Transform _packedSpot; // 쉬는 동안 다음 장물이 자라는 바닥이다
    [SerializeField] private SpriteRenderer _packedLoot;
    [SerializeField] private Sprite[] _orderIcons; // LootKind 순서다

    private HeistGame _game;
    private HeistPriceTable _prices;
    private EffectMeter _meter;

    private void OnEnable()
    {
        _errandArea.Pressed += OnErrandAreaPressed;
        _bossArea.Pressed += OnBossAreaPressed;
        _errandTag.Pressed += OnErrandTagPressed;
        _bossTag.Pressed += OnBossTagPressed;
        _safe.Pressed += OnSafePressed;
    }

    private void OnDisable()
    {
        _errandArea.Pressed -= OnErrandAreaPressed;
        _bossArea.Pressed -= OnBossAreaPressed;
        _errandTag.Pressed -= OnErrandTagPressed;
        _bossTag.Pressed -= OnBossTagPressed;
        _safe.Pressed -= OnSafePressed;
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _meter = new EffectMeter(game, prices);
        _errand.Begin(game.ErrandPlacedCount);
        _boss.Begin(game.AutoLiftCount);
        _rack.Begin(game);
        _safe.Begin(game);
        _shelf.Begin(game);
        _errandSpot.Begin(HasStaff(HeistPurchase.Errand));
        _bossSpot.Begin(HasStaff(HeistPurchase.Boss));
        _desk.Begin(_errandSpot.IsFilled || _bossSpot.IsFilled);
        _rackSpot.Begin(_rack.HasGear);
        _safeSpot.Begin(game.StageIndex > 0);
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
        _safeSpot.Follow(_game.StageIndex > 0);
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

    private void OnSafePressed()
    {
        Money amount = _game.EmptySafe();

        if (amount.Amount > 0m)
        {
            _amounts.Show(_safe.Top.position, amount.Amount, SafeAmountSize);
        }
    }

    private bool HasStaff(HeistPurchase staff) => _game.Levels.GetCount(staff) > 0;

    private void ShowOffers()
    {
        ShowTag(_errandTag, HeistPurchase.Errand, _errandTop);
        ShowTag(_bossTag, HeistPurchase.Boss, _bossTop);

        // 두 직원이 붙어 있어 값표를 나란히 두면 겹친다. 심부름꾼을 고용한 뒤에는 그 자리에 주문서도 걸린다.
        PriceTagView raisedTag = HasStaff(HeistPurchase.Errand) ? _errandTag : _bossTag;

        // 숨은 값표는 자리를 새로 잡지 않으므로 올리면 매 프레임 밀려난다.
        if (raisedTag.isActiveAndEnabled)
        {
            raisedTag.transform.position += Vector3.up * (TagRowPixels * _camera.pixelHeight / 720f);
        }

        LootKind? order = _game.ErrandLoot;
        _orderNote.SetActive(_errandSpot.IsFilled);
        _restingMark.SetActive(order == null);
        _orderIcon.enabled = order.HasValue;

        if (order.HasValue)
        {
            _orderIcon.sprite = _orderIcons[(int)order.Value];
        }

        ShowPacking(order);
    }

    // 다음에 놓을 장물이 자라며 빛깔이 짙어지고, 다 차면 놓을 때를 기다린다.
    private void ShowPacking(LootKind? order)
    {
        bool isPacking = _errandSpot.IsFilled && order.HasValue;
        _packedSpot.gameObject.SetActive(isPacking);

        if (!isPacking)
        {
            return;
        }

        float ready = (float)_game.ErrandReadyRatio;
        _packedLoot.sprite = _orderIcons[(int)order.Value];
        _packedLoot.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.5f, 1f, ready));
        _packedSpot.localScale = Vector3.one * Mathf.Lerp(PackedStartRatio, 1f, ready);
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
        tag.Describe(staff, _meter);
    }

    private void ShowTip()
    {
        string text = null;
        Transform target = null;

        if (!_game.IsFinished)
        {
            text = FindTip(out target);
        }

        _tip.Show(text, target);
    }

    private string FindTip(out Transform target)
    {
        if (_errandArea.IsPointed(_camera))
        {
            target = _errandTop;
            return DescribeStaff(HeistPurchase.Errand);
        }

        if (_bossArea.IsPointed(_camera))
        {
            target = _bossTop;
            return DescribeStaff(HeistPurchase.Boss);
        }

        if (_safe.Area.IsPointed(_camera))
        {
            target = _safe.Top;
            return TipBubbleView.Compose("금고", DescribeSafe());
        }

        return _rack.FindTip(_camera, out target);
    }

    private string DescribeSafe()
    {
        if (_game.StageIndex == 0)
        {
            return "구역을 차지하면 상납금 시작";
        }

        return $"{_prices.Tuning.TributePeriodSeconds:0}초마다 차지한 구역의 상납금\n"
            + $"금고에 남긴 상납금의 이자 +{_prices.Tuning.SafeInterestRatio * PercentScale:0.#}%\n클릭: 모두 꺼내기";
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
                : $"\n현재: {order}\n클릭: 다른 장물로";
        }

        return TipBubbleView.Compose(AntGuide.FindName(staff), job);
    }
}
