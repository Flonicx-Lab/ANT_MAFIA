using UnityEngine;

// 가게 옆 아지트의 자리들을 엔진과 맞추고, 직원을 사고 심부름꾼이 놓을 장물을 고르게 한다.
public class HideoutView : MonoBehaviour
{
    private const string RestingText = "휴식 중";
    private const decimal PercentScale = 100m;
    private const float PackedStartRatio = 0.35f; // 막 놓은 뒤의 크기다
    private const float SafeTipDelay = 1.2f; // 받은 값이 뜨는 동안 금고의 설명이 가리지 않게 한다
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
    [SerializeField] private Transform _errandTop; // 설명 풍선이 뜨는 머리 위다
    [SerializeField] private Transform _bossTop;
    [SerializeField] private PriceTagView _errandTag;
    [SerializeField] private PriceTagView _bossTag;
    [SerializeField] private Transform _errandNail; // 상인 옆 벽에서 값표가 걸리는 못이다
    [SerializeField] private Transform _bossNail;
    [SerializeField] private PriceTagView[] _merchantTags; // 개미굴 값표까지 상인 옆에 걸린 모두다
    [SerializeField] private GameObject _orderNote; // 벽에 꽂은 주문서다
    [SerializeField] private SpriteRenderer _orderIcon;
    [SerializeField] private GameObject _restingMark;
    [SerializeField] private Transform _packedSpot; // 쉬는 동안 다음 장물이 자라는 책상 위다
    [SerializeField] private SpriteRenderer _packedLoot;
    [SerializeField] private Sprite[] _orderIcons; // LootKind 순서다

    private HeistGame _game;
    private HeistPriceTable _prices;
    private float _safeTipWait;

    private void OnEnable()
    {
        _errandArea.Pressed += OnErrandAreaPressed;
        _errandTag.Pressed += OnErrandTagPressed;
        _bossTag.Pressed += OnBossTagPressed;
        _safe.Pressed += OnSafePressed;
    }

    private void OnDisable()
    {
        _errandArea.Pressed -= OnErrandAreaPressed;
        _errandTag.Pressed -= OnErrandTagPressed;
        _bossTag.Pressed -= OnBossTagPressed;
        _safe.Pressed -= OnSafePressed;
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _errand.Begin(game.ErrandPlacedCount);
        _boss.Begin(game.AutoLiftCount);
        _rack.Begin(game);
        _safe.Begin(game);
        _shelf.Begin(game);
        _errandSpot.Begin(HasStaff(HeistPurchase.Errand));
        _bossSpot.Begin(HasStaff(HeistPurchase.Boss));
        _desk.Begin(_errandSpot.IsFilled);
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
        _desk.Follow(_errandSpot.IsFilled);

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
        _safeTipWait -= deltaSeconds;
        ShowOffers();
        ShowTip();
    }

    private void OnErrandAreaPressed()
    {
        if (_errandSpot.IsFilled && !_game.IsFinished)
        {
            _game.SelectNextErrandLoot();
            SoundPlayer.Instance.PlayClick();
        }
    }

    private void OnErrandTagPressed()
    {
        SoundPlayer.Instance.PlayPurchase(_game.Buy(HeistPurchase.Errand));
    }

    private void OnBossTagPressed()
    {
        SoundPlayer.Instance.PlayPurchase(_game.Buy(HeistPurchase.Boss));
    }

    private void OnSafePressed()
    {
        Money amount = _game.EmptySafe();

        if (amount.Amount > 0m)
        {
            _safeTipWait = SafeTipDelay;
            SoundPlayer.Instance.Play(SoundCue.PickUp);
            _amounts.Show(_safe.Top.position, amount.Amount, SafeAmountSize);
        }
    }

    private bool HasStaff(HeistPurchase staff) => _game.Levels.GetCount(staff) > 0;

    private void ShowOffers()
    {
        ShowTag(_errandTag, HeistPurchase.Errand, _errandNail);
        ShowTag(_bossTag, HeistPurchase.Boss, _bossNail);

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

    private void ShowTag(PriceTagView tag, HeistPurchase staff, Transform nail)
    {
        if (_game.IsFinished || _game.Levels.CheckOffer(staff, _game.StageIndex) != HeistFailure.None)
        {
            tag.Hide();
            return;
        }

        Money cost = _game.Levels.GetCost(staff);
        tag.Show(cost.Amount, _game.CanPay(cost), _camera.WorldToScreenPoint(nail.position));
    }

    private void ShowTip()
    {
        string text = null;
        Transform target = null;

        if (!_game.IsFinished)
        {
            text = FindTip(out target);
        }

        _tip.Show(text, target, target == null ? default : FindArea(target));
    }

    // 직원과 물건의 풍선은 머리 위에 띄우되, 걸려 있는 값표를 덮지 않게 그 줄 위로 올린다.
    private Rect FindArea(Transform target)
    {
        if (target is RectTransform tag)
        {
            return TipBubbleView.FindArea(tag);
        }

        Vector2 point = _camera.WorldToScreenPoint(target.position);
        point.y = Mathf.Max(point.y, FindTagRowTop());

        return new Rect(point, Vector2.zero);
    }

    // 걸린 값표가 없으면 0이다.
    private float FindTagRowTop()
    {
        PriceTagView shownTag = System.Array.Find(_merchantTags, tag => tag.isActiveAndEnabled);

        return shownTag == null ? 0f : TipBubbleView.FindArea((RectTransform)shownTag.transform).yMax;
    }

    private string FindTip(out Transform target)
    {
        if (_errandTag.IsPointed || (_errandSpot.IsFilled && _errandArea.IsPointed(_camera)))
        {
            target = _errandTag.IsPointed ? _errandTag.transform : _errandTop;
            return DescribeStaff(HeistPurchase.Errand);
        }

        if (_bossTag.IsPointed || (_bossSpot.IsFilled && _bossArea.IsPointed(_camera)))
        {
            target = _bossTag.IsPointed ? _bossTag.transform : _bossTop;
            return DescribeStaff(HeistPurchase.Boss);
        }

        if (_safeTipWait <= 0f && _safeSpot.IsFilled && _safe.Area.IsPointed(_camera))
        {
            target = _safe.Top;
            return TipBubbleView.Compose("금고", DescribeSafe());
        }

        if (_shelfSpot.IsFilled && _shelf.Area.IsPointed(_camera))
        {
            target = _shelf.Top;
            return TrophyShelfView.Tip;
        }

        return _rack.FindTip(_camera, out target);
    }

    private string DescribeSafe()
    {
        if (_game.StageIndex == 0)
        {
            return "구역 차지 후\n상납금 적립";
        }

        return $"눌러서 돈 꺼내기\n보관 이자 +{_prices.Tuning.SafeInterestRatio * PercentScale:0.#}%";
    }

    private string DescribeStaff(HeistPurchase staff)
    {
        string job = AntGuide.DescribeJob(staff, _prices.Tuning);

        if (staff == HeistPurchase.Errand && HasStaff(staff))
        {
            string order = _game.ErrandLoot.HasValue ? LootShopRow.FindName(_game.ErrandLoot.Value) : RestingText;
            job += _game.IsPlacingClosed
                ? $"\n{LootShopRow.PlacingClosedText}"
                : $"\n현재 {order}\n눌러서 변경";
        }

        return TipBubbleView.Compose(AntGuide.FindName(staff), job);
    }
}
