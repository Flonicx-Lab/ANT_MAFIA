using UnityEngine;

// 곡 하나를 서서히 들이고 물린다. 물러난 곡은 그치거나, 끊긴 자리에서 다시 부를 때까지 기다린다.
public class MusicTrack
{
    private const float RestSeconds = 0.1f; // 소리가 다 줄어든 뒤 이만큼 더 두고 멈춰야 딸깍거리지 않는다

    private readonly AudioSource _source;
    private float _goal;
    private float _seconds = 1f;
    private float _restSeconds = RestSeconds;

    public AudioClip Clip => _source.clip;

    public float Seconds => _source.time;

    public bool IsWaiting { get; private set; }

    // 화면이 오래 멈춘 사이 끝까지 가 버린 곡은 자리가 처음으로 돌아가 있으므로 남은 것이 없다고 본다.
    public float RemainingSeconds => _source.isPlaying ? _source.clip.length - _source.time : 0f;

    // 0에서 1까지다. 들리는 크기는 이것의 곡선이다.
    public float Fade { get; private set; }

    public MusicTrack(AudioSource source) => _source = source;

    public void Enter(AudioClip clip, bool isLooping, float startSeconds, float seconds)
    {
        _source.Stop();
        _source.clip = clip;
        _source.loop = isLooping;
        _source.volume = 0f;
        _source.time = startSeconds;
        _source.Play();
        Fade = 0f;
        IsWaiting = false;
        Head(1f, seconds);
    }

    public void Leave(float seconds)
    {
        IsWaiting = false;
        Head(0f, seconds);
    }

    // 물러났다가 Return을 부르면 끊긴 자리에서 이어진다.
    public void Wait(float seconds)
    {
        IsWaiting = true;
        Head(0f, seconds);
    }

    public void Return(float seconds)
    {
        if (!IsWaiting)
        {
            return;
        }

        _source.UnPause();
        IsWaiting = false;
        Head(1f, seconds);
    }

    public void Advance(float deltaSeconds, float volume)
    {
        Fade = Mathf.MoveTowards(Fade, _goal, deltaSeconds / _seconds);
        // 두 곡이 겹치는 가운데에서 전체 크기가 꺼지지 않게 곡선으로 바꾼다.
        _source.volume = volume * Mathf.Sin(Fade * Mathf.PI * 0.5f);

        if (Fade > 0f || _goal > 0f || _restSeconds <= 0f)
        {
            return;
        }

        _restSeconds -= deltaSeconds;

        if (_restSeconds > 0f)
        {
            return;
        }

        if (IsWaiting)
        {
            _source.Pause();
            return;
        }

        _source.Stop();
    }

    private void Head(float goal, float seconds)
    {
        _goal = goal;
        _seconds = seconds;
        _restSeconds = RestSeconds;
    }
}
