using UnityEngine;

// 고른 배경음과 효과음의 크기, 무음을 들고 게임 전체에 건다.
public static class VolumeManager
{
    public static float MusicRatio { get; private set; }
    public static float EffectsRatio { get; private set; }
    public static bool IsMuted { get; private set; }

    // 배경음은 전체 크기를 따르지 않으므로 스스로 이것을 곱한다.
    public static float AudibleMusicRatio => IsMuted ? 0f : MusicRatio;

    // 게임을 켤 때 저장된 값을 건다.
    public static void Load()
    {
        MusicRatio = VolumeStore.GetMusicRatio();
        EffectsRatio = VolumeStore.GetEffectsRatio();
        IsMuted = VolumeStore.GetMuted();
        Apply();
    }

    public static void Save() => VolumeStore.Save();

    public static void ChangeMusicRatio(float ratio)
    {
        MusicRatio = ratio;
        VolumeStore.SetMusicRatio(ratio);
    }

    public static void ChangeEffectsRatio(float ratio)
    {
        EffectsRatio = ratio;
        VolumeStore.SetEffectsRatio(ratio);
        Apply();
    }

    public static void ToggleMuted()
    {
        IsMuted = !IsMuted;
        VolumeStore.SetMuted(IsMuted);
        Apply();
    }

    // 전체 크기를 효과음의 크기로 쓴다. 이미 나고 있는 소리와 주인의 목소리까지 함께 바뀐다.
    private static void Apply() => AudioListener.volume = IsMuted ? 0f : EffectsRatio;
}
