using System.Collections;
using UnityEngine;

// 산 구역과 구멍 단계를 맵에 보여 준다. 돈이나 힘으로 차지하게 하고, 주인이 떠난 뒤의 상자 치우기와 화면 멀어지기를 잇는다.
public class ZoneView : MonoBehaviour
{
    private const float RevealSeconds = 0.5f;
    private const float HoleMinRatio = 0.7f;
    private const float HoleGrowthRatio = 0.5f;
    private const float HoleHalfHeight = 0.53f;
    private const float TagGapPixels = 26f;
    private const float ExitMargin = 3f;
    private const float CrateClearance = 1.7f; // 상자 가운데부터 개미 발까지 비우는 폭이다
    private const float CloseUpZoom = 0.18f; // 장물로 다가갈 때 더하는 배율이다
    private const float HeadRoom = 0.7f; // 화면 위 끝부터 개미 발까지 비우는 높이다
    // 구역 순서대로의 화면 배율이다.
    private static readonly float[] s_zooms = { 1f, 0.75f, 0.577f, 0.444f, 0.3f };
    // 그 구역을 열 때 물러나는 시간이다. 마지막 언덕에서 가장 크게, 가장 오래 물러난다.
    private static readonly float[] s_zoomSeconds = { 0f, 1f, 1.1f, 1.2f, 2f };

    [SerializeField] private Camera _camera;
    [SerializeField] private HoleView _hole;
    [SerializeField] private ClickArea _holeArea;
    [SerializeField] private Transform _underground; // 구멍 자리에 둔다. 아래 것들은 화면이 멀어져도 그대로 보인다
    [SerializeField] private CrateRowView[] _rows; // 구역을 여는 순서다
    [SerializeField] private MapGoodsView _goods;
    [SerializeField] private FogCover _fog;
    [SerializeField] private GameObject _antPrefab;
    [SerializeField] private TurfOfferView _offer;
    [SerializeField] private OwnerView[] _owners; // 구역을 여는 순서다
    [SerializeField] private TurfFightView _fight;
    [SerializeField] private TributeRunnerView _tribute;
    [SerializeField] private LampLights _lamps;
    [SerializeField] private PriceTagView _holeTag;

    private HeistGame _game;
    private HeistPriceTable _prices;
    private Vector2 _cameraHome;
    private float _cameraSize;
    private float _zoom;
    private bool _isOpening;
    private Vector2 _viewCenter; // 장물로 다가가지 않은 화면의 가운데다
    private Vector2 _closeUpPoint;
    private float _closeUpRatio;

    // 처음 화면보다 몇 배 넓게 보는지다.
    public float ViewRatio => 1f / _zoom;

    // 돈이 모여 지금 치울 수 있는 상자 줄이다. 없으면 null이다.
    public CrateRowView ClearableRow => _offer.isActiveAndEnabled && HasNextStage
        && _game.CanPay(new Money(_prices.Stages[_game.StageIndex + 1].ExpandCost))
            ? _rows[_game.StageIndex]
            : null;

    public bool CanWidenHole => _holeTag.isActiveAndEnabled && _holeTag.IsAffordable;

    // 다음 구역 주인의 머리 위다. 다 열었으면 화면 오른쪽 밖에서 소리친다.
    public Vector2 OwnerPoint => HasNextStage
        ? _owners[_game.StageIndex].HeadPoint
        : _viewCenter + new Vector2(_cameraSize / _zoom * _camera.aspect, 0f);

    private int HoleMaxCount => _prices.Purchases[HeistPurchase.HoleWidth].MaxCount;

    // 힘으로 빼앗을 때 잃은 개미를 넘겨받는다.
    public TurfFightView Fight => _fight;

    private bool HasNextStage => _game.StageIndex < _prices.Stages.Count - 1;

    private void Awake()
    {
        _cameraHome = _camera.transform.position;
        _cameraSize = _camera.orthographicSize;
    }

    private void OnEnable()
    {
        _offer.BuyPressed += OnOfferBuyPressed;
        _offer.SeizePressed += OnOfferSeizePressed;
        _holeTag.Pressed += OnHoleTagPressed;
        _holeArea.Pressed += OnHoleAreaPressed;

        foreach (CrateRowView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed += OnCrateRowPressed;
        }
    }

    private void LateUpdate()
    {
        ShowOffer();
        ShowHole();
        _tribute.Follow();
    }

    private void OnDisable()
    {
        _offer.BuyPressed -= OnOfferBuyPressed;
        _offer.SeizePressed -= OnOfferSeizePressed;
        _holeTag.Pressed -= OnHoleTagPressed;
        _holeArea.Pressed -= OnHoleAreaPressed;

        foreach (CrateRowView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed -= OnCrateRowPressed;
        }
    }

    // 그 높이에서 열린 땅의 오른쪽 끝이다. 다 열었으면 끝이 없다.
    public float FindOpenRight(float y)
    {
        CrateRowView row = FindRow(_game.StageIndex);

        return row == null ? float.PositiveInfinity : row.FindEdgeX(y);
    }

    // 저장에서 이어 온 판은 연출 없이 그 구역의 모습으로 시작한다.
    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _isOpening = false;
        _goods.Begin(game);
        StopAllCoroutines();

        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Show(i == game.StageIndex);
            _owners[i].Show(i == game.StageIndex);
        }

        _fight.Clear();
        _tribute.Begin(game);
        _lamps.Begin(game.StageIndex);

        _fog.Cover(FindRow(game.StageIndex));
        ApplyZoom(s_zooms[game.StageIndex]);
        ShowOffer();
        ShowHole();
    }

    // 그 자리를 화면의 같은 곳에 두고 살짝 다가간다. ratio가 0이면 구역의 화면으로 돌아온다.
    public void CloseUp(Vector2 point, float ratio)
    {
        _closeUpPoint = point;
        _closeUpRatio = ratio;
        ApplyZoom(_zoom);
    }

    // 구멍에서 시작해 원 하나가 다 보이는 만큼만 다가간다. 아래 끝을 잡아 지하의 상자도 화면에 남긴다.
    public void CloseUpOnHole(Vector2 center, float radius, float ratio)
    {
        float halfHeight = _cameraSize / _zoom;
        float halfWidth = halfHeight * _camera.aspect;
        Vector2 focus = new(_hole.transform.position.x, _viewCenter.y - halfHeight);
        float right = (_viewCenter.x + halfWidth - focus.x) / Mathf.Max(0.01f, center.x + radius - focus.x);
        float left = (focus.x - _viewCenter.x + halfWidth) / Mathf.Max(0.01f, focus.x - center.x + radius);
        float top = halfHeight * 2f / Mathf.Max(0.01f, center.y + radius - focus.y);
        float room = Mathf.Clamp01((Mathf.Min(right, left, top) - 1f) / CloseUpZoom);
        CloseUp(focus, ratio * room);
    }

    // 지금 눌러야 하는 장물을 구역의 단추가 덮지 않게 한다. 없으면 null이다.
    public void KeepClear(LootBiteView loot)
    {
        if (loot == null)
        {
            _offer.KeptClear = null;
            return;
        }

        Vector2 min = _camera.WorldToScreenPoint(loot.RemainingCenter - (loot.RemainingSize * 0.5f));
        Vector2 max = _camera.WorldToScreenPoint(loot.RemainingCenter + (loot.RemainingSize * 0.5f));
        _offer.KeptClear = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void OnOfferBuyPressed()
    {
        Buy();
    }

    // 개미를 잃는 쪽은 되돌릴 수 없어 글이 적힌 단추로만 고른다.
    private void OnOfferSeizePressed()
    {
        if (!_isOpening && _game.SeizeStage() == HeistFailure.None)
        {
            Open(true);
        }
    }

    private void OnCrateRowPressed()
    {
        Buy();
    }

    private void OnHoleTagPressed()
    {
        _game.Buy(HeistPurchase.HoleWidth);
    }

    private void OnHoleAreaPressed()
    {
        _game.Buy(HeistPurchase.HoleWidth);
    }

    // 여는 동안 다시 눌러 다음 구역이 열리지 않게 한다. 돈이 모자라면 아무 일도 없다.
    private void Buy()
    {
        if (!_isOpening && _game.ExpandStage() == HeistFailure.None)
        {
            Open(false);
        }
    }

    private void Open(bool isSeized)
    {
        _isOpening = true;
        _offer.Hide();
        _game.Cards.Deck.Hold();
        StartCoroutine(OpenRoutine(_game.StageIndex, isSeized));
    }

    // 주인이 떠난 뒤에야 상자를 치우고, 땅이 드러날 때 등불을 켠다.
    private IEnumerator OpenRoutine(int stageIndex, bool isSeized)
    {
        CrateRowView opened = _rows[stageIndex - 1];
        CrateRowView next = FindRow(stageIndex);
        float viewRight = _camera.transform.position.x + (_camera.orthographicSize * _camera.aspect);

        OwnerView owner = _owners[stageIndex - 1];
        yield return isSeized
            ? _fight.FightRoutine(owner, viewRight + ExitMargin)
            : owner.TakeMoneyRoutine(_hole.transform.position, viewRight + ExitMargin);
        yield return opened.CarryAwayRoutine(_antPrefab, _hole.transform.position, viewRight + ExitMargin);

        if (next != null)
        {
            next.Show(true);
            _owners[stageIndex].Show(true);
        }

        _lamps.Light(stageIndex);
        _fog.PrepareReveal(opened, next);

        for (float elapsed = 0f; elapsed < RevealSeconds; elapsed += Time.deltaTime)
        {
            _fog.Reveal(elapsed / RevealSeconds);
            yield return null;
        }

        _fog.Reveal(1f);
        float startZoom = _zoom;
        float zoomSeconds = s_zoomSeconds[stageIndex];

        for (float elapsed = 0f; elapsed < zoomSeconds; elapsed += Time.deltaTime)
        {
            ApplyZoom(Mathf.Lerp(startZoom, s_zooms[stageIndex], Mathf.SmoothStep(0f, 1f, elapsed / zoomSeconds)));
            yield return null;
        }

        ApplyZoom(s_zooms[stageIndex]);
        _game.Cards.Deck.Release();
        _isOpening = false;
    }

    private CrateRowView FindRow(int stageIndex) => stageIndex < _rows.Length ? _rows[stageIndex] : null;

    // 구멍을 화면의 같은 자리에 두고 카메라를 물린다. 지하는 거꾸로 키워 화면에서 그대로 둔다.
    private void ApplyZoom(float zoom)
    {
        _zoom = zoom;
        Vector2 hole = _hole.transform.position;
        _viewCenter = hole + ((_cameraHome - hole) / zoom);
        float closeUp = 1f + (CloseUpZoom * _closeUpRatio);
        Vector2 center = _closeUpPoint + ((_viewCenter - _closeUpPoint) / closeUp);
        _camera.orthographicSize = _cameraSize / zoom / closeUp;
        _camera.transform.position = new Vector3(center.x, center.y, _camera.transform.position.z);
        _underground.localScale = new Vector3(1f / zoom, 1f / zoom, 1f);
    }

    // 개미가 모일 수 있는 범위다. 화면 밖과 막는 상자 줄은 쓰지 않는다. 아래 끝은 구멍 쪽에서 정한다.
    private Rect FindAntArea()
    {
        Vector2 center = _viewCenter;
        float halfHeight = _cameraSize / _zoom;
        float left = center.x - (halfHeight * _camera.aspect);
        CrateRowView row = FindRow(_game.StageIndex);
        float right = row == null
            ? center.x + (halfHeight * _camera.aspect)
            : row.FindEdgeX(_hole.transform.position.y) - CrateClearance;

        return Rect.MinMaxRect(left, center.y - halfHeight, right, center.y + halfHeight - HeadRoom);
    }

    private void ShowOffer()
    {
        if (_isOpening || !HasNextStage || _game.IsFinished)
        {
            _offer.Hide();
            return;
        }

        StageSpec stage = _prices.Stages[_game.StageIndex + 1];
        Vector2 point = _camera.WorldToScreenPoint(_owners[_game.StageIndex].Position);
        _offer.Show(stage, _game.CanPay(new Money(stage.ExpandCost)), _game.CanSeizeStage(), point);
    }

    // 구멍은 화면과 함께 작아지다가 처음 폭의 0.7배에서 멈추고, 살 때마다 넓어진다.
    private void ShowHole()
    {
        int count = _game.Levels.GetCount(HeistPurchase.HoleWidth);
        float growth = 1f + (HoleGrowthRatio * count / HoleMaxCount);
        float ratio = growth * Mathf.Max(_zoom, HoleMinRatio) / _zoom;
        Rect antArea = FindAntArea();
        _hole.Resize(ratio, antArea);
        _goods.Place(_zoom, ratio, antArea);

        if (_game.IsFinished || _game.Levels.CheckOffer(HeistPurchase.HoleWidth, _game.StageIndex) != HeistFailure.None)
        {
            _holeTag.Hide();
            return;
        }

        Money cost = _game.Levels.GetCost(HeistPurchase.HoleWidth);
        Vector2 rim = (Vector2)_hole.transform.position + (Vector2.down * (HoleHalfHeight * ratio));
        Vector2 point = _camera.WorldToScreenPoint(rim);
        float gap = TagGapPixels * _camera.pixelHeight / 720f;
        _holeTag.Show(cost.Amount, _game.CanPay(cost), point + (Vector2.down * gap));
    }
}
