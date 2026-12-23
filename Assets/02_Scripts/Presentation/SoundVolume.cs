using UnityEngine;

// 고른 소리 크기와 무음을 이 기기에 저장하고 게임 전체에 건다.
public static class SoundVolume
{
    private const string RatioKey = "SoundVolume";
    private const string MutedKey = "SoundMuted";

    public static float Ratio => PlayerPrefs.GetFloat(RatioKey, 1f);
    public static bool IsMuted => PlayerPrefs.GetInt(MutedKey, 0) == 1;

    public static void ChangeRatio(float ratio)
    {
        PlayerPrefs.SetFloat(RatioKey, ratio);
        Apply();
    }

    public static void ToggleMuted()
    {
        PlayerPrefs.SetInt(MutedKey, IsMuted ? 0 : 1);
        Apply();
    }

    public static void Apply() => AudioListener.volume = IsMuted ? 0f : Ratio;
}
