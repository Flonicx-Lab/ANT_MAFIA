using System;
using System.Collections;
using UnityEngine;

// 산 구역과 구멍 단계를 맵에 보여 준다. 상납금이나 총공격으로 차지하게 하고, 주인이 떠난 뒤의 길 치우기와 화면 멀어지기를 잇는다.
public class ZoneView : MonoBehaviour
{
    private const float RevealSeconds = 0.5f;
    private const float HoleMinRatio = 0.7f;
    private const float HoleGrowthRatio = 0.5f;
    private const float ExitMargin = 3f;
    private const float BorderClearance = 1.7f; // 경계선부터 개미 발까지 비우는 폭이다
    private const float HeadRoom = 0.7f; // 화면 위 끝부터 개미 발까지 비우는 높이다
    private static readonly Vector2 s_talkRatio = new(0.45f, 0.09f); // 화면 높이로 나눈 말풍선의 크기다
    // 구역 순서대로의 화면 배율이다. 거리는 자동차가 주차 칸에 통째로 보이는 만큼 물러난다.
    private static readonly float[] s_zooms = { 1f, 0.75f, 0.577f, 0.4f, 0.3f };
    // 그 구역을 열 때 물러나는 시간이다. 마지막 언덕에서 가장 크게, 가장 오래 물러난다.
    private static readonly float[] s_zoomSeconds = { 0f, 1f, 1.1f, 1.2f, 2f };

    [SerializeField] private Camera _camera;
    [SerializeField] private Camera _guideCamera; // 색이 바뀌면 안 되는 박자 원과 금액을 화면 효과 뒤에 그린다
    [SerializeField] private HoleView _hole;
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
    [SerializeField] private NightGrade _grade;
    [SerializeField] private PriceTagView _holeTag;
    [SerializeField] private Transform _holeNail; // 상인 옆 벽에서 값표가 걸리는 못이다

    private HeistManager _heist;
    private HeistPriceTable _prices;
    private ZoneCamera _view;
    private bool _isOpening;
    private OwnerView _speaker; // 말풍선의 주인이다. 떠나는 동안에도 다음 주인이 설 때까지 남는다

    public bool HasHoleTag => _holeTag.isActiveAndEnabled;

    // 다 열었으면 화면 오른쪽 밖에서 소리친다.
    public Vector2 OwnerCryPoint => _speaker != null
        ? _speaker.CryPoint
        : _view.ViewCenter + new Vector2(_view.HalfWidth, 0f);

    // 주인이 있을 때만 읽는다.
    public Vector2 OwnerHeadPoint => _speaker.HeadPoint;

    // 처음 화면보다 몇 배 넓게 보고 있는지다. 다가간 만큼은 넣지 않는다.
    public float ViewRatio => 1f / _view.Zoom;

    // 다 열었으면 마지막 주인이 밖에서 소리친다.
    public int OwnerIndex { get; private set; }

    public bool HasOwner => _speaker != null && !_speaker.HasLeft;

    public bool IsOwnerGone => _speaker != null && _speaker.HasLeft;

    public bool IsOwnerBusy => _isOpening || _heist.IsFinished;

    // 방금 한 말이 다 뜨는 데 걸리는 시간이다. 떠나는 주인이 말을 마치고 간다.
    public float SpeechSeconds { private get; set; }

    // 말하는 주인이 부르는 상납금이다.
    public string TollText => _heist.Zone.Toll.ToCostText();

    private int HoleMaxCount => _prices.Purchases[HeistPurchase.HoleWidth].MaxCount;

    // 총공격에 나선 개미가 설 자리를 정한다.
    public TurfFightView Fight => _fight;

    private bool HasNextStage => _heist.Zone.StageIndex < _prices.Stages.Count - 1;

    public event Action<OwnerMood> OwnerSpoke;

    private void Awake()
    {
        _view = new ZoneCamera(_camera, _guideCamera, _underground);
    }

    private void OnEnable()
    {
        _meet.TributeChosen += OnMeetTributeChosen;
        _meet.AttackChosen += OnMeetAttackChosen;
        _holeTag.Pressed += OnHoleTagPressed;

        foreach (BorderView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed += OnBorderPressed;
        }
    }

    private void Update()
    {
        if (_isOpening || !HasNextStage || _heist.IsFinished)
        {
            _meet.Leave();
            return;
        }

        _meet.Follow(_owners[_heist.Zone.StageIndex]);
    }

    private void LateUpdate()
    {
        _view.Follow(Time.deltaTime);
        ShowHole();
        _tribute.Follow();
    }

    private void OnDisable()
    {
        _meet.TributeChosen -= OnMeetTributeChosen;
        _meet.AttackChosen -= OnMeetAttackChosen;
        _holeTag.Pressed -= OnHoleTagPressed;

        foreach (BorderView row in _rows)
        {
            row.GetComponent<ClickArea>().Pressed -= OnBorderPressed;
        }
    }

    // 그 높이에서 열린 땅의 오른쪽 끝이다. 다 열었으면 끝이 없다.
    public float FindOpenRight(float y)
    {
        BorderView row = FindRow(_heist.Zone.StageIndex);

        return row == null ? float.PositiveInfinity : row.FindEdgeX(y);
    }

    // 다음 구역의 주인이나 그 말풍선에 가리는 자리다.
    public bool HidesOwner(Rect area)
    {
        return HasNextStage && (_owners[_heist.Zone.StageIndex].Overlaps(area) || FindTalkArea().Overlaps(area));
    }

    // 저장에서 이어 온 판은 연출 없이 그 구역의 모습으로 시작한다.
    public void Begin(HeistManager heist, HeistPriceTable prices)
    {
        _heist = heist;
        _prices = prices;
        _isOpening = false;
        _goods.Begin(heist);
        StopAllCoroutines();

        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Show(i == heist.Zone.StageIndex);
            _owners[i].Show(i == heist.Zone.StageIndex);
        }

        ChooseSpeaker(heist.Zone.StageIndex);

        _fight.Clear();
        _meet.Begin(heist);
        _tribute.Begin(heist);
        _lamps.Begin(heist.Zone.StageIndex);
        _grade.Begin(heist.Zone.StageIndex);

        _fog.Cover(FindRow(heist.Zone.StageIndex));
        _view.Apply(s_zooms[heist.Zone.StageIndex]);
        ShowHole();
    }

    // 그 자리를 화면의 같은 곳에 두고 살짝 다가간다. ratio가 0이면 구역의 화면으로 돌아온다.
    // isCentered이면 놀이판 가운데로 데려오며 크게 다가간다.
    public void CloseUp(Vector2 point, float ratio, bool isCentered) => _view.CloseUp(point, ratio, isCentered);

    public void CloseUpOnHole(Vector2 center, float radius, float ratio) => _view.CloseUpOnHole(center, radius, ratio);

    public void Shake(float pixels) => _view.Shake(pixels);

    // 못에 걸린 값표가 보일 화면 자리다. 장물로 다가가는 동안에도 옆으로는 밀리지 않아 상점 기둥에 값이 잘리지 않는다.
    public Vector2 FindTagPoint(Vector2 nail)
    {
        return new Vector2(_view.FindHomeScreenX(nail.x), _camera.WorldToScreenPoint(nail).y);
    }

    // 지금 눌러 훔칠 장물이 주인과 겹치면 장물이 먼저 눌리게 한다. 없으면 null이다.
    public void KeepPressable(LootBiteView loot) => _meet.PressableLoot = loot;

    // 여는 동안 다시 눌러 다음 구역이 열리지 않게 한다.
    private void OnMeetTributeChosen()
    {
        if (!_isOpening && _heist.Zone.ExpandStage() == HeistFailure.None)
        {
            Hold();
            StartCoroutine(PayRoutine(_owners[_heist.Zone.StageIndex - 1]));
        }
    }

    private void OnMeetAttackChosen()
    {
        if (!_isOpening && _heist.Zone.AttackOwner() == HeistFailure.None)
        {
            Hold();
            StartCoroutine(AttackRoutine(_owners[_heist.Zone.StageIndex], _heist.Zone.StageIndex));
        }
    }

    private void OnBorderPressed() => _meet.PressBorder();

    private void OnHoleTagPressed()
    {
        SoundPlayer.Instance.PlayPurchase(_heist.Shop.Buy(HeistPurchase.HoleWidth));
    }

    private void Hold()
    {
        _isOpening = true;
        _meet.Leave();
        _heist.Card.Hold();
    }

    private void Release()
    {
        _heist.Card.Release();
        _isOpening = false;
    }

    private float FindExitX() => _camera.transform.position.x + (_camera.orthographicSize * _camera.aspect) + ExitMargin;

    private IEnumerator PayRoutine(OwnerView owner)
    {
        OwnerSpoke?.Invoke(OwnerMood.Leaving);
        yield return owner.TakeMoneyRoutine(_hole.transform.position, FindExitX(), SpeechSeconds);
        yield return OpenRoutine(_heist.Zone.StageIndex);
    }

    // 이기면 구역이 넘어와 있다. 지면 주인이 남아 으스댄다.
    private IEnumerator AttackRoutine(OwnerView owner, int stageIndex)
    {
        yield return _fight.FightRoutine(owner, _heist.Zone.War);

        if (_heist.Zone.StageIndex == stageIndex)
        {
            SoundPlayer.Instance.Play(SoundCue.FightLost);
            OwnerSpoke?.Invoke(OwnerMood.Won);
            yield return owner.GloatRoutine();
            Release();
            yield break;
        }

        OwnerSpoke?.Invoke(OwnerMood.Lost);
        yield return owner.FleeRoutine(FindExitX(), SpeechSeconds);
        yield return OpenRoutine(_heist.Zone.StageIndex);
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
        _grade.Enter(stageIndex, RevealSeconds + s_zoomSeconds[stageIndex]);
        _fog.PrepareReveal(opened, next);
        SoundPlayer.Instance.EnterZone(stageIndex);

        for (float elapsed = 0f; elapsed < RevealSeconds; elapsed += Time.deltaTime)
        {
            _fog.Reveal(elapsed / RevealSeconds);
            yield return null;
        }

        _fog.Reveal(1f);
        float startZoom = _view.Zoom;
        float zoomSeconds = s_zoomSeconds[stageIndex];
        SoundPlayer.Instance.PlayWithin(SoundCue.Transition, zoomSeconds);

        for (float elapsed = 0f; elapsed < zoomSeconds; elapsed += Time.deltaTime)
        {
            _view.Apply(Mathf.Lerp(startZoom, s_zooms[stageIndex], Mathf.SmoothStep(0f, 1f, elapsed / zoomSeconds)));
            yield return null;
        }

        _view.Apply(s_zooms[stageIndex]);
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
        float viewHeight = _view.FindHalfHeight(s_zooms[_heist.Zone.StageIndex]) * 2f;
        Vector2 size = s_talkRatio * viewHeight;
        Vector2 tip = _owners[_heist.Zone.StageIndex].CryPoint;

        return new Rect(tip.x - size.x, tip.y, size.x, size.y);
    }

    private BorderView FindRow(int stageIndex) => stageIndex < _rows.Length ? _rows[stageIndex] : null;

    // 개미가 모일 수 있는 범위다. 화면 밖과 막힌 길목은 쓰지 않는다. 아래 끝은 구멍 쪽에서 정한다.
    private Rect FindAntArea()
    {
        Vector2 center = _view.ViewCenter;
        float halfHeight = _view.HalfHeight;
        float left = center.x - _view.HalfWidth;
        BorderView row = FindRow(_heist.Zone.StageIndex);
        float right = row == null
            ? center.x + _view.HalfWidth
            : row.FindEdgeX(_hole.transform.position.y) - BorderClearance;

        return Rect.MinMaxRect(left, center.y - halfHeight, right, center.y + halfHeight - HeadRoom);
    }

    // 구멍은 화면과 함께 작아지다가 처음 폭의 0.7배에서 멈추고, 살 때마다 넓어진다.
    private void ShowHole()
    {
        int count = _heist.Shop.Levels.GetCappedCount(HeistPurchase.HoleWidth);
        float growth = 1f + (HoleGrowthRatio * count / HoleMaxCount);
        float ratio = growth * Mathf.Max(_view.Zoom, HoleMinRatio) / _view.Zoom;
        Rect antArea = FindAntArea();
        _hole.Resize(ratio, antArea);
        _goods.Place(_view.Zoom, ratio, antArea);
        _holeTag.Follow(_heist, HeistPurchase.HoleWidth, FindTagPoint(_holeNail.position));
    }
}
