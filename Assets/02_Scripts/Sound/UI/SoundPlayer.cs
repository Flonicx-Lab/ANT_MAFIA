using System;
using System.Collections;
using UnityEngine;

// 소리 이름을 받아 음량, 간격, 정적을 지켜 재생한다.
public class SoundPlayer : MonoBehaviour
{
    private const float PitchSpread = 0.05f;
    private const float StompSemitones = 2f;
    private const float RefusalPitch = 0.7f;
    private const float QuietRatio = 0.45f; // 자주 되풀이되는 큰 소리를 줄이는 정도다
    private const int TributeCount = 3;
    private const float TributeGapSeconds = 0.25f;
    private const float StageMusicRatio = 0.3f; // 북이 들려야 하는 동안의 배경음이다
    private const float FightFadeSeconds = 0.3f;
    private const float TailFadeSeconds = 0.35f;
    private const float CutSeconds = 0.05f; // 나던 효과음을 딸깍거리지 않게 끊는 시간이다
    private const float ChargeFadeSeconds = 0.4f; // 싸움 소리 밑으로 잦아드는 시간이다
    // 연달아 맞출 때마다 한 음씩 오르는 장음계의 반음 수다. 달의 여덟 번째가 한 옥타브 위다.
    private static readonly int[] s_ringSemitones = { 0, 2, 4, 5, 7, 9, 11, 12 };
    // 각설탕, 도넛, 수박, 자동차, 달의 순서다. 큰 장물일수록 낮다.
    private static readonly float[] s_landPitches = { 1.15f, 1f, 0.88f, 0.76f, 0.65f };

    [SerializeField] private MusicPlayer _music;
    [SerializeField] private AudioSource[] _effects; // 돌아가며 쓴다. 음높이가 다른 소리가 서로를 바꾸지 않게 여럿이다
    [SerializeField] private AudioSource _button; // 판을 멈춘 동안에도 난다
    [SerializeField] private Sound[] _sounds; // SoundCue 순서다

    private float[] _playedTimes;
    private int _nextEffect;

    [Serializable]
    private struct Sound
    {
        public string Name; // 넣을 파일의 이름이다
        public AudioClip Clip; // 비어 있으면 이 소리만 나지 않는다
        [Range(0f, 1f)] public float Volume;
        public float GapSeconds; // 이보다 자주 내지 않는다
        public bool IsVaried; // 낼 때마다 음높이를 조금 바꾼다
        [Range(0f, 1f)] public float DuckRatio; // 나는 동안 배경음에 곱한다. 0이면 배경음을 그대로 둔다
        public AudioSource OwnSource; // 긴 소리가 다른 소리에 밀려 끊기지 않게 혼자 쓴다. 비어 있으면 돌려 쓴다
    }

    public static SoundPlayer Instance { get; private set; }

    // 정적을 깨지 않게 새 소리를 내지 않는 동안이다.
    public bool IsSilent { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _playedTimes = new float[_sounds.Length];
        Array.Fill(_playedTimes, float.NegativeInfinity);
        _button.ignoreListenerPause = true;
        VolumeManager.Load();
    }

    // 로그인 창이 떴다.
    public void BeginLogin() => _music.PlayLogin();

    // 놀이 화면이 열렸다.
    public void BeginRun(int stageIndex)
    {
        IsSilent = false;
        _music.Begin(stageIndex);
        Play(SoundCue.Transition);
    }

    public void EnterZone(int stageIndex) => _music.EnterZone(stageIndex);

    // 통째로 옮기는 음악을 startSeconds부터 튼다. 음원이 비어 있으면 북소리가 들리게 배경음을 낮춘다.
    public void BeginBeat(float startSeconds)
    {
        if (_music.HasBeat)
        {
            _music.EnterBeat(startSeconds);
            return;
        }

        _music.SetStageRatio(StageMusicRatio);
    }

    // 상자로 떨어지는 장물이면 BeginSilence까지 음악을 잇는다.
    public void EndBeat(bool isFalling)
    {
        _music.SetStageRatio(1f);

        if (!isFalling)
        {
            _music.LeaveBeat();
        }
    }

    // 멈춤 창에서 배경음의 크기를 고르는 동안 지금 곡을 들려준다.
    public void PreviewMusic() => _music.Preview();

    // 주인이 말하는 동안 배경음이 조금 물러난다.
    public void SetSpeaking(bool isSpeaking) => _music.SetSpeaking(isSpeaking);

    // 신문이 곡의 박자에 맞춰 펼쳐지므로 곡을 낮추지 않는다. 도장이 나는 동안만 스스로 물러난다.
    public void BeginResult()
    {
        _music.SetStageRatio(1f);
        _music.PlayClear();
    }

    // 배경음과 나고 있던 효과음까지 끈다. EndSilence를 부를 때까지 새 효과음도 나지 않는다.
    public void BeginSilence()
    {
        IsSilent = true;
        _music.SetSilent(true);
        _music.LeaveBeat();
        StartCoroutine(CutRoutine());
    }

    public void EndSilence()
    {
        IsSilent = false;
        _music.SetSilent(false);
    }

    // 화면 움직임이 끝나는 때에 소리도 멀어지듯 잦아들게 한다. 음원이 더 짧으면 그대로 다 난다.
    public void PlayWithin(SoundCue cue, float seconds)
    {
        Play(cue);
        StartCoroutine(EndRoutine(cue, seconds));
    }

    // 함성은 끊지 않고 싸움 소리 밑으로 잦아들게 한다.
    public void BeginFight()
    {
        Play(SoundCue.Fight);
        StartCoroutine(FadeRoutine(SoundCue.Charge, ChargeFadeSeconds));
    }

    // 먼지가 걷힐 때 싸움 소리도 함께 그친다.
    public void EndFight() => StartCoroutine(FadeRoutine(SoundCue.Fight, FightFadeSeconds));

    // 화면을 건너뛰어 맞지 않게 된 소리를 끊는다. 제 AudioSource가 있는 소리만 끊는다.
    public void Cut(SoundCue cue) => StartCoroutine(FadeRoutine(cue, CutSeconds));

    public void Play(SoundCue cue) => PlayEffect(cue, 1f, 1f);

    public void PlayQuietly(SoundCue cue) => PlayEffect(cue, QuietRatio, 1f);

    // 그 장물의 음원이 비어 있으면 다 함께 쓰는 소리를 큰 장물일수록 낮게 낸다.
    public void PlayLanding(LootKind kind)
    {
        SoundCue cue = SoundCue.LandSugar + (int)kind;

        if (_sounds[(int)cue].Clip != null)
        {
            Play(cue);
            return;
        }

        PlayEffect(SoundCue.Land, 1f, s_landPitches[(int)SideLoot.GetHome(kind)]);
    }

    // 밟을수록 낮게 울려 달이 깊이 박히는 것이 들린다. count는 1부터다.
    public void PlayMoonStomp(int count) => PlayEffect(SoundCue.Thump, 1f, Mathf.Pow(2f, -count * StompSemitones / 12f));

    // hitCount는 1부터다.
    public void PlayRingHit(int hitCount)
    {
        int semitones = s_ringSemitones[Mathf.Min(hitCount, s_ringSemitones.Length) - 1];
        PlayEffect(SoundCue.RingHit, 1f, Mathf.Pow(2f, semitones / 12f));
    }

    // 다리가 달까지 자라는 동안 음이 한 옥타브 오른다.
    public void PlayBridgeStep(float builtRatio) => PlayEffect(SoundCue.BridgeStep, 1f, Mathf.Pow(2f, builtRatio));

    // 두 자판을 섞어 같은 소리가 이어지지 않게 한다.
    public void PlayTyping() => Play(UnityEngine.Random.value < 0.5f ? SoundCue.TypeKey : SoundCue.TypeKeyDeep);

    public void PlayClick() => PlayButton(1f);

    public void PlayRefusal() => PlayButton(RefusalPitch);

    // 샀으면 구매를, 못 샀으면 거절을 낸다.
    public void PlayPurchase(HeistFailure result)
    {
        if (result == HeistFailure.None)
        {
            Play(SoundCue.Buy);
            return;
        }

        PlayRefusal();
    }

    // 상납금을 세어 넘기듯 지폐 소리를 잇는다.
    public void PlayTribute() => StartCoroutine(TributeRoutine());

    private IEnumerator TributeRoutine()
    {
        for (int i = 0; i < TributeCount; i++)
        {
            Play(SoundCue.Tribute);
            yield return new WaitForSeconds(TributeGapSeconds);
        }
    }

    private IEnumerator CutRoutine()
    {
        float[] startVolumes = Array.ConvertAll(_effects, effect => effect.volume);

        for (float elapsed = 0f; elapsed < CutSeconds && IsSilent; elapsed += Time.deltaTime)
        {
            for (int i = 0; i < _effects.Length; i++)
            {
                _effects[i].volume = startVolumes[i] * (1f - (elapsed / CutSeconds));
            }

            yield return null;
        }

        if (IsSilent)
        {
            Array.ForEach(_effects, effect => effect.Stop());
        }
    }

    private IEnumerator EndRoutine(SoundCue cue, float seconds)
    {
        yield return new WaitForSeconds(seconds - TailFadeSeconds);
        yield return FadeRoutine(cue, TailFadeSeconds);
    }

    // 화면과 함께 느려지고 멈추게 게임 시간으로 줄인다. 제 AudioSource가 있는 소리만 줄인다.
    private IEnumerator FadeRoutine(SoundCue cue, float seconds)
    {
        AudioSource source = _sounds[(int)cue].OwnSource;
        float startVolume = source.volume;

        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
        {
            source.volume = startVolume * (1f - (elapsed / seconds));
            yield return null;
        }

        source.Stop();
    }

    private void PlayEffect(SoundCue cue, float volumeRatio, float pitch)
    {
        // 정적에 막힌 소리는 낸 것으로 치지 않는다.
        if (IsSilent || !TryMark(cue))
        {
            return;
        }

        Sound sound = _sounds[(int)cue];
        float spread = sound.IsVaried ? UnityEngine.Random.Range(-PitchSpread, PitchSpread) : 0f;
        AudioSource source = sound.OwnSource != null ? sound.OwnSource : TakeEffect();
        Emit(source, sound, volumeRatio, pitch * (1f + spread));

        // 자주 되풀이되어 작게 내는 소리에는 음악이 출렁이지 않게 한다.
        if (sound.DuckRatio > 0f && volumeRatio == 1f)
        {
            _music.DuckWhile(source, sound.DuckRatio);
        }
    }

    private void PlayButton(float pitch)
    {
        if (TryMark(SoundCue.Click))
        {
            Emit(_button, _sounds[(int)SoundCue.Click], 1f, pitch);
        }
    }

    // 간격이 아직 안 됐으면 거짓이다.
    private bool TryMark(SoundCue cue)
    {
        int index = (int)cue;

        if (Time.unscaledTime - _playedTimes[index] < _sounds[index].GapSeconds)
        {
            return false;
        }

        _playedTimes[index] = Time.unscaledTime;

        return true;
    }

    // 쉬는 것을 먼저 쓰고, 모두 나는 중이면 가장 오래전에 쓴 것을 끊는다.
    private AudioSource TakeEffect()
    {
        for (int i = 0; i < _effects.Length; i++)
        {
            int index = (_nextEffect + i) % _effects.Length;

            if (!_effects[index].isPlaying)
            {
                _nextEffect = index;
                break;
            }
        }

        AudioSource effect = _effects[_nextEffect];
        _nextEffect = (_nextEffect + 1) % _effects.Length;

        return effect;
    }

    private static void Emit(AudioSource source, Sound sound, float volumeRatio, float pitch)
    {
        if (sound.Clip == null)
        {
            return;
        }

        source.clip = sound.Clip;
        source.volume = sound.Volume * volumeRatio;
        source.pitch = pitch;
        source.Play();
    }
}
