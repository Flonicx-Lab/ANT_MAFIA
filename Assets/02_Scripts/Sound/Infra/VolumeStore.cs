using UnityEngine;

// 고른 소리 크기와 무음을 이 기기에 남기고 가져온다.
public static class VolumeStore
{
    private const string MusicKey = "MusicVolume";
    private const string EffectsKey = "EffectsVolume";
    private const string BothKey = "SoundVolume"; // 크기가 하나이던 때의 값이다. 고른 적이 없는 막대가 이어받는다
    private const string MutedKey = "SoundMuted";

    public static float GetMusicRatio() => GetRatio(MusicKey);

    public static float GetEffectsRatio() => GetRatio(EffectsKey);

    public static bool GetMuted() => PlayerPrefs.GetInt(MutedKey, 0) == 1;

    public static void SetMusicRatio(float ratio) => PlayerPrefs.SetFloat(MusicKey, ratio);

    public static void SetEffectsRatio(float ratio) => PlayerPrefs.SetFloat(EffectsKey, ratio);

    public static void SetMuted(bool isMuted) => PlayerPrefs.SetInt(MutedKey, isMuted ? 1 : 0);

    public static void Save() => PlayerPrefs.Save();

    private static float GetRatio(string key) => PlayerPrefs.GetFloat(key, PlayerPrefs.GetFloat(BothKey, 1f));
}
