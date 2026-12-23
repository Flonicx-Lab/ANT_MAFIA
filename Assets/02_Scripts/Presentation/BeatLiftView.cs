using UnityEngine;

// 처음 통째로 옮기는 장물의 박자를 음악에 맞춰 판정하고, 누를 때를 줄어드는 원으로 알린다.
public class BeatLiftView : MonoBehaviour
{
    private const int RingSegments = 64;
    private const float SecondsPerMinute = 60f;
    private const int BeatsPerPress = 2;
    private const float RingMargin = 0.35f;
    private const float RingStartScale = 2.2f;
    private const float RingWidth = 0.2f; // 붓 자국이 갈라져 보이는 만큼 넉넉하다
    private const float FlashSeconds = 0.25f;
    private const float JoltSeconds = 0.24f;
    private const float JoltHeight = 0.16f;
    private const int JoltCrumbCount = 6;
    private const float ZoomSeconds = 0.45f;
    private const float ZoomHoldSeconds = 0.7f; // 돈다발이 솟아 땅에 닿을 때까지다
    private const int RingOrder = 800; // 장물과 개미보다 앞이다

    [SerializeField] private GroundDustView _dust;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private PassageView _passage;
    [SerializeField] private Material _ringMaterial;
    [SerializeField] private AudioSource _music;
    [SerializeField] private float _musicBpm = 126f;
    [SerializeField] private float _firstBeatSeconds; // 음원에서 첫 누름을 맞출 자리다
    [SerializeField] private float[] _toleranceSeconds = { 0.2f, 0.18f, 0.16f, 0.14f, 0.12f }; // LootKind 순서다
    [SerializeField] private Color _targetColor = new(1f, 0.95f, 0.8f, 0.9f);
    [SerializeField] private Color _beatColor = new(1f, 0.96f, 0.86f, 0.6f); // 맞춘 원의 금색과 헷갈리지 않게 옅은 크림색이다
    [SerializeField] private Color _hitColor = new(1f, 0.773f, 0.29f, 1f);
    [SerializeField] private Color _missColor = new(0.36f, 0.27f, 0.3f, 1f); // 붉은색은 싸움에만 쓴다

    private LineRenderer _targetRing;
    private LineRenderer _beatRing;
    private HeistGame _game;
    private Loot _loot;
    private BeatJudge _judge;
    private float _flashSeconds;
    private Color _flashColor;
    private bool _isJolting;
    private float _joltAge = JoltSeconds;
    private float _zoomRatio;
    private float _zoomHold;
    private Vector2 _zoomCenter;
    private float _zoomRadius;

    private float IntervalSeconds => SecondsPerMinute / _musicBpm * BeatsPerPress;

    // 달의 마지막 박자를 기다리거나, 맞춘 뒤 달이 구멍까지 가는 중이다.
    private bool IsLastMoonBeat => _judge != null && _loot.Kind == LootKind.Moon
        && _judge.HitCount >= LiftYard.GetBeatCount(LootKind.Moon) - 1;

    private void Awake()
    {
        _targetRing = CreateRing("TargetRing");
        _beatRing = CreateRing("BeatRing");
    }

    public void Begin(HeistGame game) => _game = game;

    // 엔진을 진행하기 전에 부른다. 이번 프레임에 맞춘 박자만큼 바로 나아간다.
    public void Follow(float deltaSeconds)
    {
        _flashSeconds -= deltaSeconds;

        if (_game.BeatLoot != _loot)
        {
            StartJudging(_game.BeatLoot);
        }

        if (_judge != null)
        {
            Apply(_judge.Advance((decimal)deltaSeconds));
        }

        _game.IsCrewWatching = IsLastMoonBeat;
    }

    public void Press()
    {
        if (_judge != null)
        {
            Apply(_judge.Press());
        }
    }

    // 장물이 이번 프레임의 자리에 놓인 뒤에 부른다.
    public void Draw(LootBiteView view, float deltaSeconds)
    {
        Jolt(view, deltaSeconds);
        FollowZoom(view, deltaSeconds);
        bool isShown = view != null && _judge != null && !_judge.IsArrived;
        _targetRing.enabled = isShown;
        _beatRing.enabled = isShown && _judge.IsJudgingBeat && (float)_judge.SecondsToCenter < IntervalSeconds;

        if (!isShown)
        {
            return;
        }

        float radius = CalculateRadius(view);
        Color targetColor = _flashSeconds > 0f ? _flashColor : _targetColor;
        DrawRing(_targetRing, view.RemainingCenter, radius, targetColor);

        if (_beatRing.enabled)
        {
            float remaining = Mathf.Clamp01((float)_judge.SecondsToCenter / IntervalSeconds);
            DrawRing(_beatRing, view.RemainingCenter, radius * Mathf.Lerp(1f, RingStartScale, remaining), _beatColor);
        }
    }

    // 맞춘 순간 개미가 함께 발을 굴러 장물이 들썩이고 발밑에 먼지가 일고 부스러기가 떨어진다.
    private void Jolt(LootBiteView view, float deltaSeconds)
    {
        if (view == null)
        {
            return;
        }

        if (_isJolting)
        {
            _isJolting = false;
            _joltAge = 0f;

            if (!view.Lift.IsAloft)
            {
                _dust.Show(view.Lift.FootPoint, view.RemainingSize.x);
                _crumbs.Burst(view.RemainingCenter, view.transform.position.y, JoltCrumbCount, view.CrumbColor);
            }
        }

        _joltAge += deltaSeconds;
        view.Lift.Jolt(JoltHeight * Mathf.Sin(Mathf.Clamp01(_joltAge / JoltSeconds) * Mathf.PI));
    }

    // 놓치면 바로 물러나고, 맞추면 돈다발이 나온 뒤 물러난다.
    private void FollowZoom(LootBiteView view, float deltaSeconds)
    {
        bool isWaiting = IsLastMoonBeat || (_game.IsFinished && _passage.IsDropping(LootKind.Moon));
        _zoomHold = isWaiting && _game.IsFinished ? ZoomHoldSeconds : _zoomHold - deltaSeconds;
        float goal = isWaiting || _zoomHold > 0f ? 1f : 0f;

        if (goal == 0f && _zoomRatio == 0f)
        {
            return;
        }

        if (view != null)
        {
            _zoomCenter = view.RemainingCenter;
            _zoomRadius = CalculateRadius(view) * RingStartScale;
        }

        _zoomRatio = Mathf.MoveTowards(_zoomRatio, goal, deltaSeconds / ZoomSeconds);
        _zone.CloseUpOnHole(_zoomCenter, _zoomRadius, Mathf.SmoothStep(0f, 1f, _zoomRatio));
    }

    private static float CalculateRadius(LootBiteView view) => (view.RemainingSize.x * 0.5f) + RingMargin;

    private void StartJudging(Loot loot)
    {
        _loot = loot;
        _judge = null;

        if (loot == null)
        {
            _music.Stop();
            return;
        }

        _judge = new BeatJudge((decimal)LiftYard.GetLeadSeconds(loot.Kind), (decimal)IntervalSeconds,
            (decimal)_toleranceSeconds[(int)loot.Kind], LiftYard.GetBeatCount(loot.Kind));
        PlayMusic();
    }

    // 음원이 비어 있으면 원만 보고 누른다.
    private void PlayMusic()
    {
        _music.Stop();

        if (_music.clip == null)
        {
            return;
        }

        float startSeconds = _firstBeatSeconds - ((float)LiftYard.GetLeadSeconds(_loot.Kind) + IntervalSeconds);
        _music.time = Mathf.Max(0f, startSeconds);
        _music.PlayDelayed(Mathf.Max(0f, -startSeconds));
    }

    private void Apply(BeatResult result)
    {
        if (result == BeatResult.None)
        {
            return;
        }

        _flashSeconds = FlashSeconds;
        _flashColor = result == BeatResult.Failed ? _missColor : _hitColor;

        if (result == BeatResult.Failed)
        {
            _game.RestartBeat();
            PlayMusic();
            return;
        }

        _isJolting = true;
        _game.AdvanceBeat(result == BeatResult.Arrived);
    }

    private LineRenderer CreateRing(string ringName)
    {
        LineRenderer ring = new GameObject(ringName).AddComponent<LineRenderer>();
        ring.transform.SetParent(transform, false);
        ring.sharedMaterial = _ringMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = RingSegments;
        ring.widthMultiplier = RingWidth;
        ring.sortingOrder = RingOrder;
        ring.enabled = false;

        return ring;
    }

    private static void DrawRing(LineRenderer ring, Vector2 center, float radius, Color color)
    {
        ring.startColor = color;
        ring.endColor = color;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            ring.SetPosition(i, center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius));
        }
    }
}
