using UnityEngine;

// 처음 통째로 옮기는 장물의 박자를 음악에 맞춰 판정하고, 누를 때를 줄어드는 원으로 알린다.
public class BeatLiftView : MonoBehaviour
{
    private const int RingSegments = 64;
    private const float SecondsPerMinute = 60f;
    private const int BeatsPerPress = 2;
    private const float RingMargin = 0.35f;
    private const float RingStartScale = 2.2f;
    private const float RingWidth = 0.09f;
    private const float FlashSeconds = 0.25f;
    private const int RingOrder = 800; // 장물과 개미보다 앞이다

    [SerializeField] private Material _ringMaterial;
    [SerializeField] private AudioSource _music;
    [SerializeField] private float _musicBpm = 126f;
    [SerializeField] private float _firstBeatSeconds; // 음원에서 첫 누름을 맞출 자리다
    [SerializeField] private float[] _toleranceSeconds = { 0.2f, 0.18f, 0.16f, 0.14f, 0.12f }; // LootKind 순서다
    [SerializeField] private Color _targetColor = new(1f, 0.95f, 0.8f, 0.9f);
    [SerializeField] private Color _beatColor = new(1f, 0.75f, 0.2f, 1f);
    [SerializeField] private Color _hitColor = new(0.45f, 1f, 0.45f, 1f);
    [SerializeField] private Color _missColor = new(1f, 0.25f, 0.2f, 1f);

    private LineRenderer _targetRing;
    private LineRenderer _beatRing;
    private HeistGame _game;
    private Loot _loot;
    private BeatJudge _judge;
    private float _flashSeconds;
    private Color _flashColor;

    private float IntervalSeconds => SecondsPerMinute / _musicBpm * BeatsPerPress;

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
    }

    public void Press()
    {
        if (_judge != null)
        {
            Apply(_judge.Press());
        }
    }

    // 장물이 이번 프레임의 자리에 놓인 뒤에 부른다.
    public void Draw(LootBiteView view)
    {
        bool isShown = view != null && _judge != null && !_judge.IsArrived;
        _targetRing.enabled = isShown;
        _beatRing.enabled = isShown && _judge.IsJudgingBeat && (float)_judge.SecondsToCenter < IntervalSeconds;

        if (!isShown)
        {
            return;
        }

        float radius = (view.RemainingSize.x * 0.5f) + RingMargin;
        Color targetColor = _flashSeconds > 0f ? _flashColor : _targetColor;
        DrawRing(_targetRing, view.RemainingCenter, radius, targetColor);

        if (_beatRing.enabled)
        {
            float remaining = Mathf.Clamp01((float)_judge.SecondsToCenter / IntervalSeconds);
            DrawRing(_beatRing, view.RemainingCenter, radius * Mathf.Lerp(1f, RingStartScale, remaining), _beatColor);
        }
    }

    private void StartJudging(Loot loot)
    {
        _loot = loot;
        _judge = null;

        if (loot == null)
        {
            _music.Stop();
            return;
        }

        _judge = new BeatJudge((decimal)LiftYard.BeatLeadSeconds, (decimal)IntervalSeconds,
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

        float startSeconds = _firstBeatSeconds - ((float)LiftYard.BeatLeadSeconds + IntervalSeconds);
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
