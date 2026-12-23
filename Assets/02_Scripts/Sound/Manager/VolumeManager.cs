using UnityEngine;

// 고른 배경음과 효과음의 크기, 무음을 이 기기에 저장하고 게임 전체에 건다.
public static class VolumeManager
{
    private const string MusicKey = "MusicVolume";
    private const string EffectsKey = "EffectsVolume";
    private const string BothKey = "SoundVolume"; // 크기가 하나이던 때의 값이다. 고른 적이 없는 막대가 이어받는다
    private const string MutedKey = "SoundMuted";

    public static float MusicRatio { get; private set; }
    public static float EffectsRatio { get; private set; }
    public static bool IsMuted { get; private set; }

    // 배경음은 전체 크기를 따르지 않으므로 스스로 이것을 곱한다.
    public static float AudibleMusicRatio => IsMuted ? 0f : MusicRatio;

    // 게임을 켤 때 저장된 값을 건다.
    public static void Load()
    {
        MusicRatio = FindRatio(MusicKey);
        EffectsRatio = FindRatio(EffectsKey);
        IsMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
        Apply();
    }

    public static void ChangeMusicRatio(float ratio)
    {
        MusicRatio = ratio;
        PlayerPrefs.SetFloat(MusicKey, ratio);
    }

    public static void ChangeEffectsRatio(float ratio)
    {
        EffectsRatio = ratio;
        PlayerPrefs.SetFloat(EffectsKey, ratio);
        Apply();
    }

    public static void ToggleMuted()
    {
        IsMuted = !IsMuted;
        PlayerPrefs.SetInt(MutedKey, IsMuted ? 1 : 0);
        Apply();
    }

    // 전체 크기를 효과음의 크기로 쓴다. 이미 나고 있는 소리와 주인의 목소리까지 함께 바뀐다.
    private static void Apply() => AudioListener.volume = IsMuted ? 0f : EffectsRatio;

    private static float FindRatio(string key) => PlayerPrefs.GetFloat(key, PlayerPrefs.GetFloat(BothKey, 1f));
}
