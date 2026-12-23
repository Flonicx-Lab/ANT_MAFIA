using System;
using System.Collections;
using UnityEngine;

// 산 구역과 구멍 단계를 맵에 보여 준다. 상납금이나 총공격으로 차지하게 하고, 주인이 떠난 뒤의 길 치우기와 화면 멀어지기를 잇는다.
public class ZoneView : MonoBehaviour
{
    private const float RevealSeconds = 0.5f;
    private const float HoleMinRatio = 0.7f;
    private const float HoleGrowthRatio = 0.5f;
    private const float HoleHalfHeight = 0.53f;
    private const float TagGapPixels = -6f; // 끈의 고리가 구멍 테두리에 걸치게 위로 올린다
    private const float ExitMargin = 3f;
    private const float BorderClearance = 1.7f; // 경계선부터 개미 발까지 비우는 폭이다
    private const float CloseUpZoom = 0.18f; // 장물로 다가갈 때 더하는 배율이다
    private const float HeadRoom = 0.7f; // 화면 위 끝부터 개미 발까지 비우는 높이다
    private static readonly Vector2 s_talkRatio = new(0.45f, 0.09f); // 화면 높이로 나눈 말풍선의 크기다
    // 구역 순서대로의 화면 배율이다. 거리는 자동차가 주차 칸에 통째로 보이는 만큼 물러난다.
    private static readonly float[] s_zooms = { 1f, 0.75f, 0.577f, 0.4f, 0.3f };
    // 그 구역을 열 때 물러나는 시간이다. 마지막 언덕에서 가장 크게, 가장 오래 물러난다.
    private static readonly float[] s_zoomSeconds = { 0f, 1f, 1.1f, 1.2f, 2f };

    [SerializeField] private Camera _camera;
    [SerializeField] private HoleView _hole;
    [SerializeField] private ClickArea _holeArea;
    [SerializeField] private Transform _underground; // 구멍 자리에 둔다. 아래 것들은 화면이 멀어져도 그대로 보인다
    [SerializeField] private BorderView[] _rows; // 구역을 여는 순서다
    [SerializeField] private MapGoodsView _goods;
    [SerializeField] private FogCover _fog;
    [SerializeField] private GameObject _antPrefab;
    [SerializeField] private OwnerMeetView _meet;
    [SerializeField] private OwnerView[] _owners; // 구역을 여는 순서다
    [SerializeField] private TurfFightView _fight;
    [SerializeField] private TributeRunnerView _tribute;
    [SerializeField] private LampLights _lamps;
    [SerializeField] private PriceTagView _holeTag;

    private HeistGame _game;
    private HeistPriceTable _prices;
    private EffectMeter _meter;
    private Vector2 _cameraHome;
    private float _cameraSize;
    private float _zoom;
    private bool _isOpening;
    private OwnerView _speaker; // 말풍선의 주인이다. 떠나는 동안에도 다음 주인이 설 때까지 남는다
    private Vector2 _viewCenter; // 장물로 다가가지 않은 화면의 가운데다
    private Vector2 _closeUpPoint;
    private float _closeUpRatio;

    public bool CanWidenHole => _holeTag.isActiveAndEnabled && _holeTag.IsAffordable;

    // 다 열었으면 화면 오른쪽 밖에서 소리친다.
    public Vector2 OwnerCryPoint => _speaker != null
        ? _speaker.CryPoint
        : _viewCenter + new Vector2(_cameraSize / _zoom * _camera.aspect, 0f);

    // 다 열었으면 마지막 주인이 밖에서 소리친다.
    public int OwnerIndex { get; private set; }

    public bool HasOwner => _speaker != null && !_speaker.HasLeft;

    public bool IsOwnerGone => _speaker != null && _speaker.HasLeft;

    public bool IsOwnerBusy => _isOpening || _game.IsFinished;

    // 말하는 주인이 부르는 상납금이다.
    public string TollText => new Money(_prices.Stages[OwnerIndex + 1].ExpandCost).ToCostText();

    private int HoleMaxCount => _prices.Purchases[HeistPurchase.HoleWidth].MaxCount;

    // 총공격에 나선 개미가 설 자리를 정한다.
    public TurfFightView Fight => _fight;

    private bool HasNextStage => _game.StageIndex < _prices.Stages.Count - 1;

    public event Action<OwnerMood> OwnerSpoke;

    private void Awake()
    {
        _cameraHome = _camera.transform.position;
        _cameraSize = _camera.orthographicSize;
    }

    private void OnEnable()
    {
        _meet.TributeChosen += OnMeetTributeChosen;
        _meet.AttackChosen += OnMeetAttackChosen;
        _holeTag.Pressed += OnHoleTagPressed;
        _holeArea.Pressed += OnHoleAreaPressed;

        foreach (BorderView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed += OnBorderPressed;
        }
    }

    private void Update()
    {
        if (_isOpening || !HasNextStage || _game.IsFinished)
        {
            _meet.Leave();
            return;
        }

        _meet.Follow(_owners[_game.StageIndex]);
    }

    private void LateUpdate()
    {
        ShowHole();
        _tribute.Follow();
    }

    private void OnDisable()
    {
        _meet.TributeChosen -= OnMeetTributeChosen;
        _meet.AttackChosen -= OnMeetAttackChosen;
        _holeTag.Pressed -= OnHoleTagPressed;
        _holeArea.Pressed -= OnHoleAreaPressed;

        foreach (BorderView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed -= OnBorderPressed;
        }
    }

    // 그 높이에서 열린 땅의 오른쪽 끝이다. 다 열었으면 끝이 없다.
    public float FindOpenRight(float y)
    {
        BorderView row = FindRow(_game.StageIndex);

        return row == null ? float.PositiveInfinity : row.FindEdgeX(y);
    }

    // 다음 구역의 주인이나 그 말풍선에 가리는 자리다.
    public bool HidesOwner(Rect area)
    {
        return HasNextStage && (_owners[_game.StageIndex].Overlaps(area) || FindTalkArea().Overlaps(area));
    }

    // 저장에서 이어 온 판은 연출 없이 그 구역의 모습으로 시작한다.
    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _meter = new EffectMeter(game, prices);
        _isOpening = false;
        _goods.Begin(game);
        StopAllCoroutines();

        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Show(i == game.StageIndex);
            _owners[i].Show(i == game.StageIndex);
        }

        ChooseSpeaker(game.StageIndex);

        _fight.Clear();
        _meet.Begin(game, prices);
        _tribute.Begin(game);
        _lamps.Begin(game.StageIndex);

        _fog.Cover(FindRow(game.StageIndex));
        ApplyZoom(s_zooms[game.StageIndex]);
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

    // 지금 눌러 훔칠 장물이 주인과 겹치면 장물이 먼저 눌리게 한다. 없으면 null이다.
    public void KeepPressable(LootBiteView loot) => _meet.PressableLoot = loot;

    // 여는 동안 다시 눌러 다음 구역이 열리지 않게 한다.
    private void OnMeetTributeChosen()
    {
        if (!_isOpening && _game.ExpandStage() == HeistFailure.None)
        {
            Hold();
            StartCoroutine(PayRoutine(_owners[_game.StageIndex - 1]));
        }
    }

    private void OnMeetAttackChosen()
    {
        if (!_isOpening && _game.AttackOwner() == HeistFailure.None)
        {
            Hold();
            StartCoroutine(AttackRoutine(_owners[_game.StageIndex], _game.StageIndex));
        }
    }

    private void OnBorderPressed() => _meet.PressBorder();

    private void OnHoleTagPressed()
    {
        _game.Buy(HeistPurchase.HoleWidth);
    }

    private void OnHoleAreaPressed()
    {
        _game.Buy(HeistPurchase.HoleWidth);
    }

    private void Hold()
    {
        _isOpening = true;
        _meet.Leave();
        _game.Cards.Deck.Hold();
    }

    private void Release()
    {
        _game.Cards.Deck.Release();
        _isOpening = false;
    }

    private float FindExitX() => _camera.transform.position.x + (_camera.orthographicSize * _camera.aspect) + ExitMargin;

    private IEnumerator PayRoutine(OwnerView owner)
    {
        OwnerSpoke?.Invoke(OwnerMood.Leaving);
        yield return owner.TakeMoneyRoutine(_hole.transform.position, FindExitX());
        yield return OpenRoutine(_game.StageIndex);
    }

    // 이기면 구역이 넘어와 있다. 지면 주인이 남아 으스댄다.
    private IEnumerator AttackRoutine(OwnerView owner, int stageIndex)
    {
        yield return _fight.FightRoutine(owner, _game.War);

        if (_game.StageIndex == stageIndex)
        {
            OwnerSpoke?.Invoke(OwnerMood.Won);
            yield return owner.GloatRoutine();
            Release();
            yield break;
        }

        OwnerSpoke?.Invoke(OwnerMood.Lost);
        yield return owner.FleeRoutine(FindExitX());
        yield return OpenRoutine(_game.StageIndex);
    }

    // 주인이 떠난 뒤에야 길을 치우고, 땅이 드러날 때 등불을 켠다.
    private IEnumerator OpenRoutine(int stageIndex)
    {
        BorderView opened = _rows[stageIndex - 1];
        BorderView next = FindRow(stageIndex);
        yield return opened.CarryAwayRoutine(_antPrefab, _hole.transform.position, FindExitX());

        if (next != null)
        {
            next.Show(true);
            _owners[stageIndex].Show(true);
        }

        ChooseSpeaker(stageIndex);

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
        Release();
    }

    private void ChooseSpeaker(int stageIndex)
    {
        OwnerIndex = Mathf.Min(stageIndex, _owners.Length - 1);
        _speaker = stageIndex < _owners.Length ? _owners[stageIndex] : null;
    }

    // 가장 긴 말이 주인 왼쪽 위에 뜰 때 덮는 땅이다. 풍선은 화면에서 늘 같은 크기라 멀어질수록 넓은 땅을 덮는다.
    private Rect FindTalkArea()
    {
        float viewHeight = _cameraSize * 2f / s_zooms[_game.StageIndex];
        Vector2 size = s_talkRatio * viewHeight;
        Vector2 tip = _owners[_game.StageIndex].CryPoint;

        return new Rect(tip.x - size.x, tip.y, size.x, size.y);
    }

    private BorderView FindRow(int stageIndex) => stageIndex < _rows.Length ? _rows[stageIndex] : null;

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

    // 개미가 모일 수 있는 범위다. 화면 밖과 막힌 길목은 쓰지 않는다. 아래 끝은 구멍 쪽에서 정한다.
    private Rect FindAntArea()
    {
        Vector2 center = _viewCenter;
        float halfHeight = _cameraSize / _zoom;
        float left = center.x - (halfHeight * _camera.aspect);
        BorderView row = FindRow(_game.StageIndex);
        float right = row == null
            ? center.x + (halfHeight * _camera.aspect)
            : row.FindEdgeX(_hole.transform.position.y) - BorderClearance;

        return Rect.MinMaxRect(left, center.y - halfHeight, right, center.y + halfHeight - HeadRoom);
    }

    // 구멍은 화면과 함께 작아지다가 처음 폭의 0.7배에서 멈추고, 살 때마다 넓어진다.
    private void ShowHole()
    {
        int count = _game.Levels.GetCappedCount(HeistPurchase.HoleWidth);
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
        _holeTag.Describe(HeistPurchase.HoleWidth, _meter);
    }
}
