using System.Collections;
using UnityEngine;

// 산 구역과 구멍 단계를 맵에 보여 준다. 값표를 붙이고, 누르면 사고, 상자 치우기와 화면 멀어지기를 잇는다.
public class ZoneView : MonoBehaviour
{
    private const float RevealSeconds = 0.5f;
    private const float ZoomSeconds = 1f;
    private const float HoleMinRatio = 0.7f;
    private const float HoleGrowthRatio = 0.5f;
    private const float HoleHalfHeight = 0.53f;
    private const float TagGapPixels = 26f;
    private const float ExitMargin = 3f;
    private const float CrateClearance = 1.7f; // 상자 가운데부터 개미 발까지 비우는 폭이다
    private const float HeadRoom = 0.7f; // 화면 위 끝부터 개미 발까지 비우는 높이다
    private const float SectionLineOffset = 1.625f; // 배율 1에서 구멍 가운데부터 단면선까지다
    // 구역 순서대로의 화면 배율이다.
    private static readonly float[] s_zooms = { 1f, 0.75f, 0.58f, 0.47f, 0.4f };

    [SerializeField] private Camera _camera;
    [SerializeField] private HoleView _hole;
    [SerializeField] private ClickArea _holeArea;
    [SerializeField] private Transform _underground; // 구멍 자리에 둔다. 아래 것들은 화면이 멀어져도 그대로 보인다
    [SerializeField] private CrateRowView[] _rows; // 구역을 여는 순서다
    [SerializeField] private FogCover _fog;
    [SerializeField] private ClothHemView _hem;
    [SerializeField] private GameObject _antPrefab;
    [SerializeField] private PriceTagView _zoneTag;
    [SerializeField] private PriceTagView _holeTag;

    private HeistGame _game;
    private HeistPriceTable _prices;
    private Vector2 _cameraHome;
    private float _cameraSize;
    private float _zoom;
    private float _hemShadeRatio; // 식탁보 구간이 잠겨 있으면 1이다
    private bool _isOpening;

    private int HoleMaxCount => _prices.Purchases[HeistPurchase.HoleWidth].MaxCount;

    private bool HasNextStage => _game.StageIndex < _prices.Stages.Count - 1;

    private void Awake()
    {
        _cameraHome = _camera.transform.position;
        _cameraSize = _camera.orthographicSize;
    }

    private void OnEnable()
    {
        _zoneTag.Pressed += OnZoneTagPressed;
        _holeTag.Pressed += OnHoleTagPressed;
        _holeArea.Pressed += OnHoleAreaPressed;

        foreach (CrateRowView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed += OnCrateRowPressed;
        }
    }

    private void LateUpdate()
    {
        ShowZoneTag();
        ShowHole();
    }

    private void OnDisable()
    {
        _zoneTag.Pressed -= OnZoneTagPressed;
        _holeTag.Pressed -= OnHoleTagPressed;
        _holeArea.Pressed -= OnHoleAreaPressed;

        foreach (CrateRowView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed -= OnCrateRowPressed;
        }
    }

    // 저장에서 이어 온 판은 연출 없이 그 구역의 모습으로 시작한다.
    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _isOpening = false;
        StopAllCoroutines();

        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Show(i == game.StageIndex);
        }

        _fog.Cover(FindRow(game.StageIndex));
        _hemShadeRatio = game.StageIndex == 0 ? 1f : 0f;
        ApplyZoom(s_zooms[game.StageIndex]);
        ShowZoneTag();
        ShowHole();
    }

    private void OnZoneTagPressed()
    {
        Expand();
    }

    private void OnCrateRowPressed()
    {
        Expand();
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
    private void Expand()
    {
        if (_isOpening || _game.ExpandStage() != HeistFailure.None)
        {
            return;
        }

        _isOpening = true;
        _zoneTag.Hide();
        StartCoroutine(OpenRoutine(_game.StageIndex));
    }

    private IEnumerator OpenRoutine(int stageIndex)
    {
        CrateRowView opened = _rows[stageIndex - 1];
        CrateRowView next = FindRow(stageIndex);
        float viewRight = _camera.transform.position.x + (_camera.orthographicSize * _camera.aspect);

        yield return opened.CarryAwayRoutine(_antPrefab, _hole.transform.position, viewRight + ExitMargin);

        if (next != null)
        {
            next.Show(true);
        }

        _fog.PrepareReveal(opened, next);

        for (float elapsed = 0f; elapsed < RevealSeconds; elapsed += Time.deltaTime)
        {
            _fog.Reveal(elapsed / RevealSeconds);
            _hemShadeRatio = stageIndex == 1 ? 1f - (elapsed / RevealSeconds) : 0f;
            ApplyZoom(_zoom);
            yield return null;
        }

        _fog.Reveal(1f);
        _hemShadeRatio = 0f;
        float startZoom = _zoom;

        for (float elapsed = 0f; elapsed < ZoomSeconds; elapsed += Time.deltaTime)
        {
            ApplyZoom(Mathf.Lerp(startZoom, s_zooms[stageIndex], Mathf.SmoothStep(0f, 1f, elapsed / ZoomSeconds)));
            yield return null;
        }

        ApplyZoom(s_zooms[stageIndex]);
        _isOpening = false;
    }

    private CrateRowView FindRow(int stageIndex) => stageIndex < _rows.Length ? _rows[stageIndex] : null;

    // 구멍을 화면의 같은 자리에 두고 카메라를 물린다. 지하는 거꾸로 키워 화면에서 그대로 둔다.
    private void ApplyZoom(float zoom)
    {
        _zoom = zoom;
        Vector2 hole = _hole.transform.position;
        Vector2 center = hole + ((_cameraHome - hole) / zoom);
        _camera.orthographicSize = _cameraSize / zoom;
        _camera.transform.position = new Vector3(center.x, center.y, _camera.transform.position.z);
        _underground.localScale = new Vector3(1f / zoom, 1f / zoom, 1f);
        _hem.Show(hole.y - (SectionLineOffset / zoom), zoom, _hemShadeRatio);
    }

    // 개미가 모일 수 있는 범위다. 화면 밖과 막는 상자 줄은 쓰지 않는다. 아래 끝은 구멍 쪽에서 정한다.
    private Rect FindAntArea()
    {
        Vector2 center = _camera.transform.position;
        float halfHeight = _camera.orthographicSize;
        float left = center.x - (halfHeight * _camera.aspect);
        CrateRowView row = FindRow(_game.StageIndex);
        float right = row == null
            ? center.x + (halfHeight * _camera.aspect)
            : row.FindEdgeX(_hole.transform.position.y) - CrateClearance;

        return Rect.MinMaxRect(left, center.y - halfHeight, right, center.y + halfHeight - HeadRoom);
    }

    private void ShowZoneTag()
    {
        if (_isOpening || !HasNextStage || _game.IsFinished)
        {
            _zoneTag.Hide();
            return;
        }

        decimal cost = _prices.Stages[_game.StageIndex + 1].ExpandCost;
        Vector2 point = _camera.WorldToScreenPoint(_rows[_game.StageIndex].TagPoint);
        _zoneTag.Show(cost, _game.CanPay(new Money(cost)), point);
    }

    // 구멍은 화면과 함께 작아지다가 처음 폭의 0.7배에서 멈추고, 살 때마다 넓어진다.
    private void ShowHole()
    {
        int count = _game.Levels.GetCount(HeistPurchase.HoleWidth);
        float growth = 1f + (HoleGrowthRatio * count / HoleMaxCount);
        float ratio = growth * Mathf.Max(_zoom, HoleMinRatio) / _zoom;
        _hole.Resize(ratio, FindAntArea());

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
