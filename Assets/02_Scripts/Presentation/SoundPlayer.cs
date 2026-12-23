using System;
using System.Collections;
using UnityEngine;

// 소리 이름을 받아 음량, 간격, 정적을 지켜 재생하고, 배경음의 크기를 순간에 맞춘다.
public class SoundPlayer : MonoBehaviour
{
    private const float PitchSpread = 0.05f;
    private const float RefusalPitch = 0.7f;
    private const float QuietRatio = 0.45f; // 자주 되풀이되는 큰 소리를 줄이는 정도다
    private const int TributeCount = 3;
    private const float TributeGapSeconds = 0.25f;
    private const float BeatMusicRatio = 0.3f;
    private const float FadeSeconds = 1f; // 배경음이 열리고 닫히는 시간이다
    private const float ReturnSeconds = 0.5f; // 정적 뒤에 배경음이 돌아오는 시간이다
    // 각설탕, 도넛, 수박, 자동차, 달의 순서다. 큰 장물일수록 낮다.
    private static readonly float[] s_landPitches = { 1.15f, 1f, 0.88f, 0.76f, 0.65f };

    [SerializeField] private AudioSource _music;
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.4f;
    [SerializeField] private AudioSource[] _effects; // 돌아가며 쓴다. 음높이가 다른 소리가 서로를 바꾸지 않게 여럿이다
    [SerializeField] private AudioSource _button; // 판을 멈춘 동안에도 난다
    [SerializeField] private Sound[] _sounds; // SoundCue 순서다

    private float[] _playedTimes;
    private int _nextEffect;
    private float _musicRatio;
    private float _fadeSeconds = FadeSeconds;
    private bool _isEnding;
    private bool _isBeating;
    private bool _isSilent;

    [Serializable]
    private struct Sound
    {
        public string Name; // 넣을 파일의 이름이다
        public AudioClip Clip; // 비어 있으면 이 소리만 나지 않는다
        [Range(0f, 1f)] public float Volume;
        public float GapSeconds; // 이보다 자주 내지 않는다
        public bool IsVaried; // 낼 때마다 음높이를 조금 바꾼다
    }

    public static SoundPlayer Instance { get; private set; }

    private float MusicGoal
    {
        get
        {
            if (_isEnding || _isSilent)
            {
                return 0f;
            }

            return _isBeating ? BeatMusicRatio : 1f;
        }
    }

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
    }

    // 게임이 느려지거나 멈춰도 제 빠르기로 커지고 작아진다.
    private void Update()
    {
        if (AudioListener.pause)
        {
            return;
        }

        _musicRatio = Mathf.MoveTowards(_musicRatio, MusicGoal, Time.unscaledDeltaTime / _fadeSeconds);
        _music.volume = _musicVolume * _musicRatio;

        if (_isEnding && _musicRatio == 0f)
        {
            _music.Stop();
        }
    }

    // 판이 열릴 때 배경음을 처음부터 튼다.
    public void BeginMusic()
    {
        _isEnding = false;
        _isBeating = false;
        _isSilent = false;
        _musicRatio = 0f;
        _fadeSeconds = FadeSeconds;
        _music.volume = 0f;

        if (_music.clip != null)
        {
            _music.Play();
        }
    }

    public void EndMusic()
    {
        _isEnding = true;
        _fadeSeconds = FadeSeconds;
    }

    // 박자를 맞추는 동안 북소리가 들리게 배경음을 낮춘다.
    public void SetBeating(bool isBeating)
    {
        _isBeating = isBeating;
        _fadeSeconds = ReturnSeconds;
    }

    // 배경음과 나고 있던 효과음까지 끈다. EndSilence를 부를 때까지 새 효과음도 나지 않는다.
    public void BeginSilence()
    {
        _isSilent = true;
        _musicRatio = 0f;
        _music.volume = 0f;
        Array.ForEach(_effects, effect => effect.Stop());
    }

    public void EndSilence()
    {
        _isSilent = false;
        _fadeSeconds = ReturnSeconds;
    }

    public void Play(SoundCue cue) => PlayEffect(cue, 1f, 1f);

    public void PlayQuietly(SoundCue cue) => PlayEffect(cue, QuietRatio, 1f);

    public void PlayLanding(LootKind kind) => PlayEffect(SoundCue.Land, 1f, s_landPitches[(int)SideLoot.GetHome(kind)]);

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

    // 상납금을 세어 넘기듯 구매 소리를 잇는다.
    public void PlayTribute() => StartCoroutine(TributeRoutine());

    private IEnumerator TributeRoutine()
    {
        for (int i = 0; i < TributeCount; i++)
        {
            Play(SoundCue.Buy);
            yield return new WaitForSeconds(TributeGapSeconds);
        }
    }

    private void PlayEffect(SoundCue cue, float volumeRatio, float pitch)
    {
        // 정적에 막힌 소리는 낸 것으로 치지 않는다.
        if (_isSilent || !TryMark(cue))
        {
            return;
        }

        Sound sound = _sounds[(int)cue];
        float spread = sound.IsVaried ? UnityEngine.Random.Range(-PitchSpread, PitchSpread) : 0f;
        Emit(TakeEffect(), sound, volumeRatio, pitch * (1f + spread));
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
