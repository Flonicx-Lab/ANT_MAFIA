using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 구역 주인의 말을 풍선에 한 글자씩 띄운다. 일이 터지면 바로 말하고, 조용하면 가끔 상황에 맞는 말을 건다.
public class OwnerCryView : MonoBehaviour
{
    private const float ReadSeconds = 2.8f; // 글이 다 뜬 뒤에 남겨 두는 시간이다
    private const float PopSeconds = 0.16f;
    private const float FadeSeconds = 0.3f;
    private const float ShakePixels = 5f;
    private const float ShakeSpeed = 55f;
    private const float ShakeSeconds = 0.6f;
    private const float MarginPixels = 14f;
    private const float PlayAreaRatio = 0.68f; // 상점 기둥이 덮지 않는 왼쪽 화면이다
    private const float MinQuietSeconds = 20f;
    private const float MaxQuietSeconds = 24f; // 자리를 기다리는 6초를 더해도 30초를 넘지 않는다
    private const float RetrySeconds = 2f; // 풍선이 장물을 가려 말을 삼켰을 때 다시 해 보는 때다
    private const float PointRestSeconds = 6f; // 주인 위를 오갈 때마다 말이 쏟아지지 않게 한다
    private const float ClearGapPixels = 8f; // 비켜선 풍선과 장물 사이다
    private const float StandGapPixels = 16f; // 박자에 튀는 장물의 원이 닿지 않는 틈이다
    private const float ShoutRetrySeconds = 0.3f; // 장물이 비켜 외칠 자리가 났는지 다시 보는 때다
    private const int PatientRetryCount = 3; // 이만큼 삼킨 뒤에는 눌러 훔칠 장물만 피한다

    private static readonly Vector2 s_tail = new(36.5f, 17.4f); // 종이 그림의 오른쪽과 아래에서 잰 꼬리 끝의 자리다
    private static readonly OwnerMood[] s_quietMoods =
    {
        OwnerMood.Idle, OwnerMood.Invite, OwnerMood.Nibbled, OwnerMood.MoneyReady, OwnerMood.AttackReady
    };

    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private OwnerMeetView _meet;
    [SerializeField] private BeatLiftView _beat;
    [SerializeField] private RectTransform _priceTags; // 말풍선이 덮지 않을 값표의 묶음이다
    [SerializeField] private RectTransform _bubble;
    [SerializeField] private Image _paper;
    [SerializeField] private Sprite _tailedPaper; // 꼬리까지 종이 한 장이다
    [SerializeField] private Sprite _plainPaper; // 화면 끝에 밀려 꼬리가 주인을 가리킬 수 없을 때 쓴다
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private OwnerVoice _voice;

    private readonly OwnerLines _lines = new();
    private readonly List<OwnerMood> _sayableMoods = new();
    private readonly BubbleSpot _spot = new();
    private HeistManager _heist;
    private Loot _stolen;
    private HenchmanView _hired; // 방금 산 부하가 말하는 동안만 있다
    private OwnerMood? _called; // 주인이 다음에 바로 할 말이다
    private OwnerMood _lastMood;
    private bool _isShouting; // 놀란 말만 풍선이 떨린다
    private bool _hasBites;
    private int _swallowCount;
    private int _seenPieces;
    private float _quietSeconds;
    private float _pointRestSeconds;
    private float _shoutRestSeconds;
    private float _showSeconds;
    private float _age;

    private bool IsShown => _age < _showSeconds;

    // 창을 열어도 거두지 않는 말이다. 통째로 들 때의 외침과 누른 것에 하는 답이다.
    private bool IsKeptByOffer => _lastMood is OwnerMood.Lifted or OwnerMood.Pressed or OwnerMood.Pestered;

    // 장물을 통째로 드는 동안의 말은 주인 곁에 빈자리가 없으면 하지 않는다. 다른 말은 비켜서서라도 한다.
    private bool MustStandBeside => _lastMood == OwnerMood.Lifted || _heist.Lift.BeatLoot != null;

    // 싸우거나 떠나는 동안과 창을 보거나 장물의 박자를 맞추는 동안에는 말을 걸지 않는다.
    private bool CanTalk => _zone.HasOwner && !_zone.IsOwnerBusy && !_meet.IsOpen && _heist.Lift.BeatLoot == null;

    private void Awake() => _bubble.gameObject.SetActive(false);

    private void OnEnable()
    {
        _zone.OwnerSpoke += OnZoneOwnerSpoke;
        _meet.OwnerCalled += OnMeetOwnerCalled;
        _meet.OwnerTouched += OnMeetOwnerTouched;
    }

    private void OnDisable()
    {
        _zone.OwnerSpoke -= OnZoneOwnerSpoke;
        _meet.OwnerCalled -= OnMeetOwnerCalled;
        _meet.OwnerTouched -= OnMeetOwnerTouched;
    }

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _stolen = null;
        _called = null;
        _hasBites = false;
        _seenPieces = 0;
        _quietSeconds = 0f;
        _pointRestSeconds = 0f;
        _shoutRestSeconds = 0f;
        _age = _showSeconds;
        _voice.Stop();
        _bubble.gameObject.SetActive(false);
    }

    public void Follow(IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        _age += deltaSeconds;
        _quietSeconds -= deltaSeconds;
        _pointRestSeconds -= deltaSeconds;
        _shoutRestSeconds -= deltaSeconds;
        KeepClear(loots);
        WatchLoots(loots);

        // 창을 열거나 말하던 주인이 떠나면 하던 말을 거둔다.
        if ((_zone.IsOwnerGone && _hired == null) || (_meet.IsOpen && !IsKeptByOffer))
        {
            Withdraw();
        }

        if (!IsShown && _quietSeconds <= 0f && CanTalk)
        {
            Talk(loots);
        }

        if (IsShown && !ShowBubble() && MustStandBeside)
        {
            Withdraw();
        }

        _bubble.gameObject.SetActive(IsShown);

        if (!IsShown)
        {
            _voice.Stop();
            return;
        }

        _label.maxVisibleCharacters = _voice.Follow(_age);
    }

    // 산 주인은 구역의 주인이 아니라 speaker의 머리 곁에서 말한다.
    public void SayHired(Henchman henchman, HenchmanView speaker)
    {
        Speak((int)henchman, OwnerMood.Hired);
        _hired = speaker;
    }

    private void OnZoneOwnerSpoke(OwnerMood mood) => Speak(mood);

    private void OnMeetOwnerCalled(OwnerMood mood)
    {
        if (IsShown && _lastMood == mood)
        {
            return;
        }

        _called = mood;
        _quietSeconds = 0f;
    }

    // 장물을 통째로 들 때의 외침은 끊지 않는다.
    private void OnMeetOwnerTouched(OwnerMood mood)
    {
        bool isPointed = mood == OwnerMood.Pointed;

        if (IsShown && (isPointed || _lastMood == OwnerMood.Lifted || _lastMood == OwnerMood.Pestered))
        {
            return;
        }

        if (isPointed && (_pointRestSeconds > 0f || _heist.Lift.BeatLoot != null))
        {
            return;
        }

        _pointRestSeconds = PointRestSeconds;
        Speak(mood);
    }

    private void WatchLoots(IReadOnlyList<LootBiteView> loots)
    {
        int pieces = 0;

        foreach (LootBiteView loot in loots)
        {
            pieces += loot.Loot.RemainingPieces;

            // 박자를 놓쳐 다시 들어도 같은 장물에는 한 번만 지른다.
            if (loot.Loot.IsTreasure && loot.Loot != _stolen && loot.Loot.IsBeingLifted && loot.Lift.HasGathered)
            {
                TryShout(loot.Loot);
            }
        }

        _hasBites |= pieces < _seenPieces;
        _seenPieces = pieces;
    }

    // 곁의 자리를 장물이나 박자 원이 덮고 있으면, 장물이 구멍 쪽으로 비켜 간 뒤에 지른다.
    private void TryShout(Loot loot)
    {
        if (_shoutRestSeconds > 0f)
        {
            return;
        }

        Speak(OwnerMood.Lifted);

        if (ShowBubble())
        {
            _stolen = loot;
            return;
        }

        _shoutRestSeconds = ShoutRetrySeconds;
        Cancel();
    }

    // 말과 목소리를 함께 거둔다. 막 시작한 말은 뜨지도 않게 한다.
    private void Withdraw()
    {
        _voice.Stop();
        _age = _age < PopSeconds ? _showSeconds : Mathf.Max(_age, _showSeconds - FadeSeconds);
    }

    // 하지 않은 말로 되돌린다.
    private void Cancel()
    {
        _voice.Stop();
        _age = _showSeconds;
        _lines.PutBackLast();
    }

    // 가만히 거는 말은 장물을 가릴 자리면 삼키고 조금 뒤에 다시 해 본다. 장물이 꽉 차도 주인이 벙어리가 되지는 않는다.
    private void Talk(IReadOnlyList<LootBiteView> loots)
    {
        OwnerMood mood = ChooseMood();
        Speak(mood);

        if (!ShowBubble() || CoversLoot(loots))
        {
            Cancel();
            _quietSeconds = RetrySeconds;
            _called = mood;
            _swallowCount++;
            return;
        }

        _swallowCount = 0;
        _hasBites &= mood != OwnerMood.Nibbled;
    }

    private OwnerMood ChooseMood()
    {
        OwnerMood? called = _called;
        _called = null;

        if (called.HasValue && CanSay(called.Value))
        {
            return called.Value;
        }

        _sayableMoods.Clear();

        foreach (OwnerMood mood in s_quietMoods)
        {
            if (mood != _lastMood && CanSay(mood))
            {
                _sayableMoods.Add(mood);
            }
        }

        return _sayableMoods.Count == 0 ? OwnerMood.Idle : _sayableMoods[Random.Range(0, _sayableMoods.Count)];
    }

    // 지금 상황과 어긋나는 말을 하지 않는다.
    private bool CanSay(OwnerMood mood)
    {
        return mood switch
        {
            OwnerMood.Invite => !_meet.HasMet,
            OwnerMood.Nibbled => _hasBites,
            OwnerMood.MoneyReady => _meet.CanPay,
            OwnerMood.AttackReady => _meet.CanWin,
            _ => true
        };
    }

    private void Speak(OwnerMood mood) => Speak(_zone.OwnerIndex, mood);

    // 꺼진 풍선은 글에 맞춰 커지지 않으므로 켠 뒤에 적는다.
    private void Speak(int ownerIndex, OwnerMood mood)
    {
        _hired = null;
        _age = 0f;
        _lastMood = mood;
        // 통째로 든 장물은 왼쪽의 구멍으로 가므로 주인의 오른쪽에서 먼저 외친다.
        _spot.Reset(mood == OwnerMood.Lifted);
        _isShouting = mood is OwnerMood.Lifted or OwnerMood.Lost;
        _quietSeconds = Random.Range(MinQuietSeconds, MaxQuietSeconds);
        _bubble.gameObject.SetActive(true);
        string line = _lines.Next(ownerIndex, mood, _zone.TollText);
        // 풍선은 처음부터 다 뜬 크기이고 글자만 가려 둔다.
        _label.text = line;
        _label.maxVisibleCharacters = 0;
        float speechSeconds = _voice.Begin(ownerIndex, line);
        _zone.SpeechSeconds = speechSeconds;
        _showSeconds = speechSeconds + ReadSeconds;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
    }

    // 꼬리 끝을 주인에게 대고 풍선을 그 곁에 놓는다. 꼬리 끝을 축으로 커져야 몸에 닿지 않는다. 곁이 비어 있으면 참이다.
    private bool ShowBubble()
    {
        float scale = _canvas.scaleFactor;
        Vector2 size = _bubble.rect.size * scale;
        Vector2 tail = s_tail * scale;
        Vector2 point = _camera.WorldToScreenPoint(_hired != null ? _hired.CryPoint : _zone.OwnerCryPoint);
        float margin = MarginPixels * scale;
        var playArea = Rect.MinMaxRect(margin, margin, (Screen.width * PlayAreaRatio) - margin, Screen.height - margin);
        _spot.SetRoom(playArea, StandGapPixels * scale);
        // 주인이 화면 오른쪽 밖이면 꼬리가 그쪽 끝을 가리킨다.
        point.x = Mathf.Min(point.x, playArea.xMax - tail.x);
        bool isBeside = _spot.TryStandBeside(point, size, tail, out Rect place);

        if (!isBeside && !MustStandBeside)
        {
            place = _spot.Find(place, playArea, ClearGapPixels * scale);
        }

        Vector2 tip = new(_spot.IsMirrored ? tail.x : size.x - tail.x, tail.y);
        float shake = Mathf.Sin(_age * ShakeSpeed) * ShakePixels * scale * Mathf.Clamp01(1f - (_age / ShakeSeconds));
        _paper.sprite = isBeside || MustStandBeside ? _tailedPaper : _plainPaper;
        _paper.transform.localScale = new Vector3(_spot.IsMirrored ? -1f : 1f, 1f, 1f);
        _bubble.pivot = tip / size;
        _bubble.position = place.position + tip + (_isShouting ? Vector2.right * shake : Vector2.zero);
        _bubble.localScale = Vector3.one * Mathf.SmoothStep(0.4f, 1f, _age / PopSeconds);
        _group.alpha = Mathf.Clamp01((_showSeconds - _age) / FadeSeconds);

        return isBeside;
    }

    // 누르거나 통째로 드는 장물과 그 박자 원, 열린 창, 값표는 말풍선이 가리지 않는다.
    private void KeepClear(IReadOnlyList<LootBiteView> loots)
    {
        _spot.ClearAreas();
        _spot.KeepClear(_priceTags);

        if (_meet.IsOpen)
        {
            _spot.KeepClear(_meet.OfferArea);
        }

        foreach (LootBiteView loot in loots)
        {
            bool hasRing = loot.Loot.IsKept || loot.Loot.IsBeatLift;

            if (!hasRing && !loot.Loot.IsBeingLifted && _hired == null)
            {
                continue;
            }

            Vector2 half = loot.RemainingSize * 0.5f;
            Vector2 min = _camera.WorldToScreenPoint(loot.RemainingCenter - half);
            Vector2 max = _camera.WorldToScreenPoint(loot.RemainingCenter + half);
            _spot.KeepClear(Rect.MinMaxRect(min.x, min.y, max.x, max.y));

            if (hasRing)
            {
                Vector2 center = _camera.WorldToScreenPoint(loot.RemainingCenter);
                Vector2 end = _camera.WorldToScreenPoint(
                    loot.RemainingCenter + (Vector2.right * _beat.FindRingReach(loot)));
                _spot.KeepClear(center, end.x - center.x);
            }
        }
    }

    // 막 뜬 풍선은 아직 작으므로 다 커진 크기로 잰다.
    private bool CoversLoot(IReadOnlyList<LootBiteView> loots)
    {
        Vector2 size = _bubble.rect.size * _canvas.scaleFactor;
        Vector2 corner = (Vector2)_bubble.position - Vector2.Scale(size, _bubble.pivot);
        Vector2 min = _camera.ScreenToWorldPoint(corner);
        Vector2 max = _camera.ScreenToWorldPoint(corner + size);
        var area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

        foreach (LootBiteView loot in loots)
        {
            bool isPressable = loot.Loot.IsTreasure && _heist.Lift.CanLift(loot.Loot);

            if (_swallowCount >= PatientRetryCount && !isPressable)
            {
                continue;
            }

            Vector2 foot = loot.transform.position;
            Vector2 whole = loot.WholeSize;

            if (area.Overlaps(new Rect(foot.x - (whole.x * 0.5f), foot.y, whole.x, whole.y)))
            {
                return true;
            }
        }

        return false;
    }
}
