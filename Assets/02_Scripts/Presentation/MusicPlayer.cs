using System;
using UnityEngine;

// 구역마다의 배경음과 결산의 곡을 겹치며 바꾸고, 크기를 순간에 맞춘다.
public class MusicPlayer : MonoBehaviour
{
    private const float CrossSeconds = 2f; // 두 곡이 겹치는 시간이다
    private const float LevelSeconds = 0.5f;

    [SerializeField] private AudioSource[] _sources; // 둘이다. 하나가 커지는 동안 다른 하나가 작아진다
    [SerializeField, Range(0f, 1f)] private float _volume = 0.4f;
    [SerializeField] private AudioClip[] _zoneClips; // 구역을 여는 순서다. 비어 있으면 가까운 앞 구역의 곡을 잇는다
    [SerializeField] private AudioClip _clearClip;

    private readonly float[] _fades = new float[2];
    private int _current;
    private bool _isStopping;
    private float _level = 1f;
    private float _levelGoal = 1f;

    // 게임이 느려지거나 멈춰도 제 빠르기로 커지고 작아진다.
    private void Update()
    {
        if (AudioListener.pause)
        {
            return;
        }

        _level = Mathf.MoveTowards(_level, _levelGoal, Time.unscaledDeltaTime / LevelSeconds);

        for (int i = 0; i < _sources.Length; i++)
        {
            float goal = i == _current && !_isStopping ? 1f : 0f;
            _fades[i] = Mathf.MoveTowards(_fades[i], goal, Time.unscaledDeltaTime / CrossSeconds);

            if (_fades[i] == 0f && goal == 0f)
            {
                _sources[i].Stop();
            }
        }

        ApplyVolume();
    }

    // 판이 열릴 때 그 구역의 곡을 처음부터 튼다.
    public void Begin(int stageIndex)
    {
        Array.ForEach(_sources, source => source.Stop());
        Array.Clear(_fades, 0, _fades.Length);
        _levelGoal = 1f;
        _level = 1f;
        SwitchTo(FindZoneClip(stageIndex), true);
    }

    // 다음 구역이 열렸다. 같은 곡이면 끊지 않는다.
    public void EnterZone(int stageIndex)
    {
        AudioClip clip = FindZoneClip(stageIndex);

        if (_sources[_current].clip != clip)
        {
            SwitchTo(clip, true);
        }
    }

    // 결산의 곡을 한 번만 튼다. 비어 있으면 배경음만 잦아든다.
    public void PlayClear() => SwitchTo(_clearClip, false);

    // 다른 소리가 들려야 하는 동안 1보다 작게 둔다.
    public void SetLevel(float ratio) => _levelGoal = ratio;

    // 서서히 작아지지 않고 바로 끊는다. SetLevel로 되돌린다.
    public void Cut()
    {
        _levelGoal = 0f;
        _level = 0f;
        ApplyVolume();
    }

    private void SwitchTo(AudioClip clip, bool isLooping)
    {
        _isStopping = clip == null;

        if (_isStopping)
        {
            return;
        }

        _current = 1 - _current;
        AudioSource source = _sources[_current];
        source.clip = clip;
        source.loop = isLooping;
        source.volume = 0f;
        _fades[_current] = 0f;
        source.Play();
    }

    private AudioClip FindZoneClip(int stageIndex)
    {
        AudioClip earlier = Array.FindLast(_zoneClips[..(stageIndex + 1)], clip => clip != null);

        return earlier != null ? earlier : Array.Find(_zoneClips, clip => clip != null);
    }

    // 겹치는 가운데에서 전체 크기가 꺼지지 않게 곡선으로 바꾼다.
    private void ApplyVolume()
    {
        for (int i = 0; i < _sources.Length; i++)
        {
            _sources[i].volume = _volume * _level * Mathf.Sin(_fades[i] * Mathf.PI * 0.5f);
        }
    }
}
