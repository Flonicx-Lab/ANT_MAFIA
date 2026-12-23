using System;
using System.Collections.Generic;
using UnityEngine;

// 로그인 창과 구역의 곡, 통째로 옮기는 음악, 결산의 곡을 겹치며 바꾸고, 고른 크기를 따르고, 큰 소리와 말이 나는 동안 물러나게 한다.
public class MusicPlayer : MonoBehaviour
{
    private const float CrossSeconds = 2f; // 두 곡이 겹치는 시간이다
    private const float LoopEnterSeconds = 0.02f; // 곡의 처음은 스스로 시작하므로 딸깍임만 막는다
    private const float BeatEnterSeconds = 0.3f;
    private const float BeatLeaveSeconds = 0.5f;
    private const float DuckSeconds = 0.1f;
    private const float ReturnSeconds = 0.5f;
    private const float VoiceRatio = 0.7f;
    private const float PreviewSeconds = 1f; // 막대를 마지막으로 움직인 뒤 더 들려주는 시간이다

    [SerializeField] private AudioSource[] _sources; // 셋이다. 구역이 잇달아 열려도 물러나던 곡을 끊지 않는다
    [SerializeField, Range(0f, 1f)] private float _volume = 0.4f;
    [SerializeField] private Song[] _zoneSongs; // 구역을 여는 순서다. 비어 있으면 가까운 앞 구역의 곡을 잇는다
    [SerializeField] private Song _loginSong; // 비어 있으면 로그인 창이 조용하다
    [SerializeField] private AudioClip _clearClip;
    [SerializeField] private AudioSource _beatSource; // 통째로 옮기는 음악이다. 음원이 비어 있으면 구역의 곡을 낮춘다
    [SerializeField, Range(0f, 1f)] private float _beatVolume = 0.4f;
    [SerializeField] private AudioSource _previewSource; // 멈춘 곡의 자리를 옮기지 않고 크기만 들려준다

    private readonly List<Duck> _ducks = new();
    private MusicTrack[] _tracks;
    private MusicTrack _beat;
    private MusicTrack _preview;
    private float _previewSeconds;
    private MusicTrack _current;
    private float _overlapSeconds; // 지금 곡의 것이다
    private float _stageRatio = 1f;
    private bool _isSpeaking;
    private bool _isSilent;
    private float _level = 1f;

    [Serializable]
    private struct Song
    {
        public AudioClip Clip;
        public float OverlapSeconds; // 끝의 여운에 처음을 이만큼 겹쳐 되풀이한다. 0이면 끝과 처음을 바로 잇는다
    }

    // 이 소리가 나는 동안 배경음에 곱한다.
    private struct Duck
    {
        public AudioSource Source;
        public AudioClip Clip;
        public float Ratio;
    }

    public bool HasBeat => _beatSource.clip != null;

    private void Awake()
    {
        _tracks = Array.ConvertAll(_sources, source => new MusicTrack(source));
        _beat = new MusicTrack(_beatSource);
        _preview = new MusicTrack(_previewSource);
        _current = _tracks[0];

        // 전체 크기는 효과음의 것이다.
        Array.ForEach(_sources, source => source.ignoreListenerVolume = true);
        _beatSource.ignoreListenerVolume = true;
        _previewSource.ignoreListenerVolume = true;
        _previewSource.ignoreListenerPause = true;
    }

    // 게임이 느려지거나 멈춰도 제 빠르기로 커지고 작아진다.
    private void Update()
    {
        FollowPreview();

        if (AudioListener.pause)
        {
            return;
        }

        float goal = FindLevelGoal();
        float seconds = goal < _level ? DuckSeconds : ReturnSeconds;
        _level = Mathf.MoveTowards(_level, goal, Time.unscaledDeltaTime / seconds);

        foreach (MusicTrack track in _tracks)
        {
            track.Advance(Time.unscaledDeltaTime, _volume * VolumeManager.AudibleMusicRatio * _level);
        }

        _beat.Advance(Time.unscaledDeltaTime, _beatVolume * VolumeManager.AudibleMusicRatio * _level);
        LoopOverTail();
    }

    public void PlayLogin() => PlaySong(_loginSong);

    // 판이 열릴 때 그 구역의 곡을 처음부터 튼다.
    public void Begin(int stageIndex)
    {
        _ducks.Clear();
        _stageRatio = 1f;
        _isSilent = false;
        PlaySong(FindSong(stageIndex));
    }

    // 다음 구역이 열렸다. 같은 곡이면 끊지 않는다.
    public void EnterZone(int stageIndex)
    {
        Song song = FindSong(stageIndex);

        if (_current.Clip != song.Clip)
        {
            PlaySong(song);
        }
    }

    // 결산의 곡을 한 번만 튼다. 비어 있으면 배경음만 잦아든다. 앞서 난 함성에 물러나지 않아야 신문이 놓이는 북이 들린다.
    public void PlayClear()
    {
        _ducks.Clear();
        _overlapSeconds = 0f;
        SwitchTo(_clearClip, false);
    }

    // 구역의 곡은 그 자리에서 기다린다.
    public void EnterBeat(float startSeconds)
    {
        _current.Wait(BeatEnterSeconds);
        _beat.Enter(_beatSource.clip, true, startSeconds, BeatEnterSeconds);
    }

    public void LeaveBeat()
    {
        _beat.Leave(_isSilent ? DuckSeconds : BeatLeaveSeconds);
        _current.Return(BeatLeaveSeconds);
    }

    // 멈춘 곡을 그 자리부터 잠깐 들려준다. 이어 부르면 그만큼 더 들려준다.
    public void Preview()
    {
        MusicTrack paused = _current.IsWaiting ? _beat : _current;

        if (_previewSeconds <= 0f && paused.Clip != null)
        {
            _preview.Enter(paused.Clip, true, paused.Seconds, DuckSeconds);
        }

        _previewSeconds = PreviewSeconds;
    }

    // 다른 소리가 들려야 하는 동안 1보다 작게 둔다.
    public void SetStageRatio(float ratio) => _stageRatio = ratio;

    public void SetSpeaking(bool isSpeaking) => _isSpeaking = isSpeaking;

    public void SetSilent(bool isSilent) => _isSilent = isSilent;

    // 큰 소리가 다 날 때까지 물러난다. 겹치면 가장 많이 줄이는 하나만 따른다.
    public void DuckWhile(AudioSource source, float ratio)
    {
        _ducks.Add(new Duck { Source = source, Clip = source.clip, Ratio = ratio });
    }

    // 창을 닫으면 본 곡이 다시 나므로 바로 물러난다.
    private void FollowPreview()
    {
        if (_previewSeconds > 0f)
        {
            _previewSeconds = AudioListener.pause ? _previewSeconds - Time.unscaledDeltaTime : 0f;

            if (_previewSeconds <= 0f)
            {
                _preview.Leave(DuckSeconds);
            }
        }

        _preview.Advance(Time.unscaledDeltaTime, _volume * VolumeManager.AudibleMusicRatio);
    }

    private float FindLevelGoal()
    {
        _ducks.RemoveAll(duck => !duck.Source.isPlaying || duck.Source.clip != duck.Clip);

        if (_isSilent)
        {
            return 0f;
        }

        float goal = _isSpeaking ? Mathf.Min(_stageRatio, VoiceRatio) : _stageRatio;

        foreach (Duck duck in _ducks)
        {
            goal = Mathf.Min(goal, duck.Ratio);
        }

        return goal;
    }

    private void PlaySong(Song song)
    {
        _overlapSeconds = song.Clip == null ? 0f : song.OverlapSeconds;
        SwitchTo(song.Clip, song.OverlapSeconds == 0f);
    }

    // 곡이 끝나기 전에 처음을 겹쳐, 끝의 여운과 처음 사이에 빈 틈이 없게 한다.
    private void LoopOverTail()
    {
        if (_overlapSeconds == 0f || _current.IsWaiting || _current.RemainingSeconds > _overlapSeconds)
        {
            return;
        }

        MusicTrack ending = _current;
        _current = FindQuietest();
        _current.Enter(ending.Clip, false, 0f, LoopEnterSeconds);
        ending.Leave(_overlapSeconds);
    }

    private void SwitchTo(AudioClip clip, bool isLooping)
    {
        _current.Leave(CrossSeconds);

        if (clip == null)
        {
            return;
        }

        _current = FindQuietest();
        _current.Enter(clip, isLooping, 0f, CrossSeconds);
    }

    private MusicTrack FindQuietest()
    {
        MusicTrack quietest = null;

        foreach (MusicTrack track in _tracks)
        {
            if (track != _current && (quietest == null || track.Fade < quietest.Fade))
            {
                quietest = track;
            }
        }

        return quietest;
    }

    private Song FindSong(int stageIndex)
    {
        Song earlier = Array.FindLast(_zoneSongs[..(stageIndex + 1)], song => song.Clip != null);

        return earlier.Clip != null ? earlier : Array.Find(_zoneSongs, song => song.Clip != null);
    }
}
