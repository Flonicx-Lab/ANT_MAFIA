using System;
using UnityEngine;

// 주인의 말을 한 글자씩 띄우며 그 글자의 목소리를 낸다.
public class OwnerVoice : MonoBehaviour
{
    private const float PitchSpread = 0.045f;

    [SerializeField] private AudioSource[] _sources; // 앞 글자의 끝과 다음 글자가 겹치므로 번갈아 쓴다. 효과음과 나눠 쓰지 않는다
    [SerializeField, Range(0f, 1f)] private float _volume = 0.2f; // 구매와 물기보다 작다
    [SerializeField] private Speaker[] _speakers; // 구역을 여는 순서다

    private OwnerSpeech _speech;
    private Speaker _speaker;
    private int _shownCount;
    private int _nextSource;
    private bool _isStopped = true;

    [Serializable]
    private struct Speaker
    {
        public string Name; // 음원 이름의 VOX_ 뒤다
        public float LetterSeconds;
        public AudioClip[] Clips; // 모음 아, 어, 오, 우, 으, 이, 에마다 부드러운 것, 터지는 것의 순서다. 비어 있으면 글자만 뜬다
    }

    // 말을 시작하고 마지막 글자까지 다 뜨는 데 걸리는 시간을 돌려준다.
    public float Begin(int ownerIndex, string line)
    {
        Stop();
        _speaker = _speakers[ownerIndex];
        _speech = new OwnerSpeech(line, _speaker.LetterSeconds);
        _shownCount = 0;
        _isStopped = false;
        SoundPlayer.Instance.SetSpeaking(true);

        return _speech.Seconds;
    }

    // 말을 시작한 뒤로 흐른 시간을 받아 지금까지 뜬 글자 수를 돌려준다.
    public int Follow(float age)
    {
        int voiceIndex = OwnerSpeech.Silent;
        float pitch = 1f;

        while (!_isStopped && _shownCount < _speech.Letters.Count && _speech.Letters[_shownCount].Seconds <= age)
        {
            OwnerSpeech.Letter letter = _speech.Letters[_shownCount];
            _shownCount++;

            if (letter.VoiceIndex != OwnerSpeech.Silent)
            {
                voiceIndex = letter.VoiceIndex;
                pitch = letter.Pitch;
            }
        }

        if (voiceIndex != OwnerSpeech.Silent)
        {
            Say(voiceIndex, pitch);
        }

        // 마지막 글자의 소리는 끝까지 난다.
        if (!_isStopped && age >= _speech.Seconds)
        {
            _isStopped = true;
            SoundPlayer.Instance.SetSpeaking(false);
        }

        return _shownCount;
    }

    // 하던 말을 멈춘다. 남은 글자도 더 뜨지 않는다.
    public void Stop()
    {
        if (_isStopped)
        {
            return;
        }

        _isStopped = true;
        SoundPlayer.Instance.SetSpeaking(false);
        Array.ForEach(_sources, source => source.Stop());
    }

    private void Say(int voiceIndex, float pitch)
    {
        AudioClip clip = _speaker.Clips[voiceIndex];

        if (clip == null || SoundPlayer.Instance.IsSilent)
        {
            return;
        }

        AudioSource source = _sources[_nextSource];
        _nextSource = (_nextSource + 1) % _sources.Length;
        source.clip = clip;
        source.volume = _volume * _speech.VolumeRatio;
        source.pitch = pitch * (1f + UnityEngine.Random.Range(-PitchSpread, PitchSpread));
        source.Play();
    }
}
