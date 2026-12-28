using UnityEngine;

// 처음 통째로 옮기는 장물의 박자를 음악에 맞춰 판정하고, 누를 때를 줄어드는 원으로 알린다.
public class BeatLiftView : MonoBehaviour
{
    private const float SecondsPerMinute = 60f;
    private const int BeatsPerPress = 2;
    private const float RingMargin = 0.35f;
    private const float RingStartScale = 2.2f;
    private const float RingWidth = 0.2f; // 붓 자국이 갈라져 보이는 만큼 넉넉하다
    private const float FlashSeconds = 0.25f;
    private const float JoltSeconds = 0.36f;
    private const float JoltHeightRatio = 0.16f; // 장물 폭에 곱한다
    private const float JoltSquash = 0.26f;
    private const float JoltDamping = 4.5f;
    private const float JoltSwings = 1.5f;
    private const float JoltFlashShare = 0.45f; // 번쩍임이 남는 동안이다
    private const float WeakestJolt = 0.55f; // 첫 박자의 세기다. 연달아 맞출수록 1까지 오른다
    private const float ShakePixels = 9f; // 1280x720 기준이다
    private const int JoltCrumbCount = 6;
    private const float MoonPower = 1.7f; // 마지막 장물이라 터짐과 흔들림을 이만큼 키운다
    private const int MoonCrumbCount = 20;
    private const float MoonCrumbSize = 3f;
    private const float ZoomSeconds = 0.45f;
    private const float ZoomHoldSeconds = 0.7f; // 돈다발이 솟아 땅에 닿을 때까지다

    [SerializeField] private GroundDustView _dust;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private PassageView _passage;
    [SerializeField] private Material _ringMaterial;
    [SerializeField] private RingPressArea _pressArea;
    [SerializeField] private AudioSource _music;
    [SerializeField] private float _musicBpm = 126f;
    [SerializeField] private float _firstBeatSeconds; // 음원에서 첫 누름을 맞출 자리다
    [SerializeField] private float[] _toleranceSeconds = { 0.2f, 0.18f, 0.16f, 0.14f, 0.12f }; // LootKind 순서다
    [SerializeField] private Color _targetColor = new(1f, 0.95f, 0.8f, 0.9f);
    [SerializeField] private Color _beatColor = new(1f, 0.96f, 0.86f, 0.6f); // 맞춘 원의 금색과 헷갈리지 않게 옅은 크림색이다
    [SerializeField] private Color _hitColor = new(1f, 0.773f, 0.29f, 1f);
    [SerializeField] private Color _missColor = new(0.36f, 0.27f, 0.3f, 1f); // 붉은색은 싸움에만 쓴다

    private BrushRing _targetRing;
    private BrushRing _beatRing;
    private BeatBurst _burst;
    private HeistManager _heist;
    private Loot _loot;
    private BeatJudge _judge;
    private MusicClock _clock; // 음원이 비어 있으면 없다
    private float _latencySeconds; // 낸 소리가 귀에 들릴 때까지다
    private bool _hasReadied; // 이번 박자의 작은 북을 쳤다
    private float _flashSeconds;
    private Color _flashColor;
    private bool _isJolting;
    private float _joltPower;
    private bool _hasHitOnce;
    private float _joltAge = JoltSeconds;
    private float _zoomRatio;
    private float _zoomHold;
    private Vector2 _zoomCenter;
    private float _zoomRadius;

    private float IntervalSeconds => SecondsPerMinute / _musicBpm * BeatsPerPress;

    // 두 원이 겹쳐 지금 누르면 맞는 때다. 이 판에서 한 번 맞추면 더 알리지 않는다.
    public bool IsCueing => !_hasHitOnce && _judge != null && _judge.IsJudgingBeat
        && Mathf.Abs((float)_judge.SecondsToCenter) <= _toleranceSeconds[(int)_loot.Kind];

    // 달의 마지막 박자를 기다리거나, 맞춘 뒤 달이 구멍까지 가는 중이다.
    private bool IsLastMoonBeat => _judge != null && _loot.Kind == LootKind.Moon
        && _judge.HitCount >= LiftYard.GetBeatCount(LootKind.Moon) - 1;

    private void Awake()
    {
        _targetRing = new BrushRing("TargetRing", transform, _ringMaterial);
        _beatRing = new BrushRing("BeatRing", transform, _ringMaterial);
        _burst = new BeatBurst(transform, _ringMaterial, _hitColor, _missColor);
    }

    private void OnEnable() => _pressArea.Pressed += Press;

    private void OnDisable() => _pressArea.Pressed -= Press;

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _hasHitOnce = false;
    }

    // 엔진을 진행하기 전에 부른다. 이번 프레임에 맞춘 박자만큼 바로 나아간다.
    public void Follow(float deltaSeconds)
    {
        _flashSeconds -= deltaSeconds;

        if (_heist.Lift.BeatLoot != _loot)
        {
            StartJudging(_heist.Lift.BeatLoot);
        }

        if (_judge != null)
        {
            Apply(_judge.Advance((decimal)deltaSeconds));
            FollowMusic();
            PlayReady();
        }

        _heist.Ant.WatchMoon(IsLastMoonBeat);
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
        _targetRing.Hide();
        _beatRing.Hide();
        _pressArea.Hide();

        if (view != null && _judge != null)
        {
            DrawRings(view);
        }

        _burst.Draw(deltaSeconds);
    }

    private void DrawRings(LootBiteView view)
    {
        float radius = FindRingRadius(view);
        float width = RingWidth * _zone.ViewRatio;
        _burst.PlaceAt(view.RemainingCenter, radius, _zone.ViewRatio);

        if (_judge.IsArrived)
        {
            return;
        }

        _pressArea.Show(view.RemainingCenter, radius + (width * 0.5f));
        _targetRing.DrawCircle(view.RemainingCenter, radius, width, _flashSeconds > 0f ? _flashColor : _targetColor);

        if (_judge.IsJudgingBeat && (float)_judge.SecondsToCenter < IntervalSeconds)
        {
            float remaining = Mathf.Clamp01((float)_judge.SecondsToCenter / IntervalSeconds);
            float scale = Mathf.Lerp(1f, RingStartScale, remaining);
            _beatRing.DrawCircle(view.RemainingCenter, radius * scale, width, _beatColor);
        }
    }

    // 맞춘 순간 장물이 번쩍이며 눌렸다 튀고, 개미가 함께 발을 굴러 발밑에 먼지가 일고 부스러기가 떨어진다.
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

            if (view.Loot.Kind == LootKind.Moon)
            {
                BreakMoon(view);
            }
            else if (!view.Lift.IsAloft)
            {
                _dust.Show(view.Lift.FootPoint, view.RemainingSize.x);
                _crumbs.Burst(view.RemainingCenter, view.transform.position.y, JoltCrumbCount, view.CrumbColor);
            }
        }

        float progress = Mathf.Clamp01(_joltAge / JoltSeconds);
        _joltAge += deltaSeconds;
        float height = JoltHeightRatio * view.RemainingSize.x * Mathf.Sin(progress * Mathf.PI);
        float squash = JoltSquash * Mathf.Exp(-JoltDamping * progress) * Mathf.Cos(progress * JoltSwings * Mathf.PI * 2f);
        float power = progress < 1f ? _joltPower : 0f;
        view.Lift.Jolt(height * power, squash * power, Mathf.Clamp01(1f - (progress / JoltFlashShare)) * power);
    }

    // 달은 떠 있어 발밑의 먼지 대신 둘레에서 달 조각이 튄다.
    private void BreakMoon(LootBiteView view)
    {
        Rect area = new(view.RemainingCenter - (view.RemainingSize * 0.5f), view.RemainingSize);
        _crumbs.Spray(area, MoonCrumbCount, view.CrumbColor, MoonCrumbSize * _zone.ViewRatio);
    }

    // 놓치면 바로 물러나고, 맞추면 돈다발이 나온 뒤 물러난다.
    private void FollowZoom(LootBiteView view, float deltaSeconds)
    {
        bool isWaiting = IsLastMoonBeat || (_heist.IsFinished && _passage.IsDropping(LootKind.Moon));
        _zoomHold = isWaiting && _heist.IsFinished ? ZoomHoldSeconds : _zoomHold - deltaSeconds;
        float goal = isWaiting || _zoomHold > 0f ? 1f : 0f;

        if (goal == 0f && _zoomRatio == 0f)
        {
            return;
        }

        if (view != null)
        {
            _zoomCenter = view.RemainingCenter;
            // 다 맞춘 뒤에는 원이 없으니 달만 다 보이면 된다. 원까지 재면 구멍이 화면 끝이라 도로 물러난다.
            bool hasRing = _judge != null && !_judge.IsArrived;
            _zoomRadius = hasRing ? FindRingRadius(view) * RingStartScale : view.RemainingSize.x * 0.5f;
        }

        _zoomRatio = Mathf.MoveTowards(_zoomRatio, goal, deltaSeconds / ZoomSeconds);
        _zone.CloseUpOnHole(_zoomCenter, _zoomRadius, Mathf.SmoothStep(0f, 1f, _zoomRatio));
    }

    public float FindRingRadius(LootBiteView view)
    {
        return (view.RemainingSize.x * 0.5f) + (RingMargin * _zone.ViewRatio);
    }

    // 가장 크게 그려질 때의 박자 원까지 다다르는 거리다.
    public float FindRingReach(LootBiteView view) => FindRingRadius(view) * RingStartScale;

    private void StartJudging(Loot loot)
    {
        // 구멍에 들어간 장물은 떨어지기 직전까지 음악이 이어진다.
        bool isFalling = loot == null && _loot.RemainingPieces == 0;
        _loot = loot;
        _judge = null;
        _clock = null;
        _hasReadied = false;

        if (loot == null)
        {
            SoundPlayer.Instance.EndBeat(isFalling);
            return;
        }

        _judge = new BeatJudge((decimal)LiftYard.GetLeadSeconds(loot.Kind), (decimal)IntervalSeconds,
            (decimal)_toleranceSeconds[(int)loot.Kind], LiftYard.GetBeatCount(loot.Kind));
        SoundPlayer.Instance.BeginBeat(StartClock());
    }

    // 음악을 틀 자리를 돌려준다. 음원이 비어 있으면 원만 보고 누른다.
    private float StartClock()
    {
        if (_music.clip == null)
        {
            _latencySeconds = 0f;
            return 0f;
        }

        AudioSettings.GetDSPBufferSize(out int blockSamples, out int blockCount);
        float blockSeconds = (float)blockSamples / AudioSettings.outputSampleRate;
        // 막 섞은 덩어리는 앞서 섞은 것이 다 나간 뒤에 들린다.
        _latencySeconds = blockSeconds * (blockCount - 1);
        _clock = new MusicClock(_firstBeatSeconds, IntervalSeconds, blockSeconds, _latencySeconds);

        return (float)_clock.FindStart((double)_judge.SecondsToCenter);
    }

    // 원이 겹치는 때를 화면 시간이 아니라 실제로 들리는 음악에 맞춘다.
    private void FollowMusic()
    {
        if (_clock == null)
        {
            return;
        }

        _clock.Follow((double)_music.timeSamples / _music.clip.frequency, Time.unscaledDeltaTime);
        _judge.Align((decimal)_clock.CalculateDrift((double)_judge.SecondsToCenter));
    }

    // 「하나, 둘」의 하나다. 누를 때보다 한 박자 앞서 들리게 친다.
    private void PlayReady()
    {
        if (_hasReadied || !_judge.IsJudgingBeat
            || (float)_judge.SecondsToCenter - _latencySeconds > IntervalSeconds / BeatsPerPress)
        {
            return;
        }

        _hasReadied = true;
        SoundPlayer.Instance.Play(SoundCue.BeatReady);
    }

    private void Apply(BeatResult result)
    {
        if (result == BeatResult.None)
        {
            return;
        }

        _hasReadied = false;

        _flashSeconds = FlashSeconds;
        _flashColor = result == BeatResult.Failed ? _missColor : _hitColor;

        if (result == BeatResult.Failed)
        {
            _burst.Miss();
            SoundPlayer.Instance.PlayRefusal();
            _heist.Lift.RestartBeat();
            return;
        }

        _hasHitOnce = true;
        SoundPlayer.Instance.Play(SoundCue.BeatHit);
        SoundPlayer.Instance.PlayRingHit(_judge.HitCount);
        float combo = (float)_judge.HitCount / LiftYard.GetBeatCount(_loot.Kind);
        _joltPower = Mathf.Lerp(WeakestJolt, 1f, combo);
        float size = _loot.Kind == LootKind.Moon ? MoonPower : 1f;
        _burst.Hit(combo, size);
        _zone.Shake(ShakePixels * _joltPower * size);

        if (_loot.Kind == LootKind.Moon)
        {
            SoundPlayer.Instance.Play(SoundCue.Thump);
        }

        _isJolting = true;
        _heist.Lift.AdvanceBeat(result == BeatResult.Arrived);
    }
}
