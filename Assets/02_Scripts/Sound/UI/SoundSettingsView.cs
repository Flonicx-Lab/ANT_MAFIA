using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 멈춤 창에서 배경음과 효과음의 크기, 무음을 고르게 하고, 고른 크기를 바로 들려준다.
public class SoundSettingsView : MonoBehaviour
{
    private const float PercentPerRatio = 100f;

    [SerializeField] private Button _muteButton;
    [SerializeField] private TMP_Text _muteLabel;
    [SerializeField] private Sprite _onPlate;
    [SerializeField] private Sprite _offPlate;
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private TMP_Text _musicLabel;
    [SerializeField] private Slider _effectsSlider;
    [SerializeField] private TMP_Text _effectsLabel;

    private bool _hasUnheardEffects;

    private void OnEnable()
    {
        _musicSlider.SetValueWithoutNotify(VolumeManager.MusicRatio);
        _effectsSlider.SetValueWithoutNotify(VolumeManager.EffectsRatio);
        _hasUnheardEffects = false;
        Refresh();
        _muteButton.onClick.AddListener(OnMuteClicked);
        _musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        _effectsSlider.onValueChanged.AddListener(OnEffectsSliderChanged);
    }

    // 끄는 동안 딸깍거리지 않게 손을 뗀 뒤에 한 번 낸다. 키보드로 바꾸면 바로 난다.
    private void Update()
    {
        Pointer pointer = Pointer.current;

        if (!_hasUnheardEffects || (pointer != null && pointer.press.isPressed))
        {
            return;
        }

        _hasUnheardEffects = false;
        SoundPlayer.Instance.PlayClick();
    }

    private void OnDisable()
    {
        _muteButton.onClick.RemoveListener(OnMuteClicked);
        _musicSlider.onValueChanged.RemoveListener(OnMusicSliderChanged);
        _effectsSlider.onValueChanged.RemoveListener(OnEffectsSliderChanged);
    }

    private void OnMuteClicked()
    {
        VolumeManager.ToggleMuted();
        Refresh();
        SoundPlayer.Instance.PlayClick();
    }

    private void OnMusicSliderChanged(float ratio)
    {
        VolumeManager.ChangeMusicRatio(ratio);
        Refresh();
        SoundPlayer.Instance.PreviewMusic();
    }

    private void OnEffectsSliderChanged(float ratio)
    {
        VolumeManager.ChangeEffectsRatio(ratio);
        Refresh();
        _hasUnheardEffects = true;
    }

    // 무음이어도 막대는 고른 크기를 그대로 보여 준다.
    private void Refresh()
    {
        _musicLabel.text = FormatPercent(_musicSlider.value);
        _effectsLabel.text = FormatPercent(_effectsSlider.value);
        _muteButton.image.sprite = VolumeManager.IsMuted ? _offPlate : _onPlate;
        _muteLabel.text = VolumeManager.IsMuted ? "꺼짐" : "켜짐";
    }

    private static string FormatPercent(float ratio) => $"{Mathf.RoundToInt(ratio * PercentPerRatio)}%";
}
