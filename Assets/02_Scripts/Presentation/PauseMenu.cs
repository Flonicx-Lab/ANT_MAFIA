using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 판을 멈추는 창을 여닫고, 그 안의 소리 크기, 전체 화면, 로그아웃을 처리한다.
public class PauseMenu : MonoBehaviour
{
    private const string VolumeKey = "SoundVolume";
    private const string MutedKey = "SoundMuted";
    private const float PercentPerRatio = 100f;

    [SerializeField] private Button _openButton;
    [SerializeField] private GameObject _window;
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private TMP_Text _volumeLabel;
    [SerializeField] private Button _muteButton;
    [SerializeField] private TMP_Text _muteLabel;
    [SerializeField] private Toggle _fullScreenToggle;
    [SerializeField] private ClickArea _fullScreenArea;
    [SerializeField] private Image _fullScreenPlate;
    [SerializeField] private TMP_Text _fullScreenLabel;
    [SerializeField] private Sprite _onPlate;
    [SerializeField] private Sprite _offPlate;
    [SerializeField] private Button _signOutButton;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private HeistSaver _saver;

    private AuthSession _session;
    private float _timeScaleBeforeOpen;
    private bool _isMuted;
    private bool _isSigningOut;
    private bool _canLeaveUnsaved;
    private string _defaultMessage;

    public bool IsOpen => _window.activeSelf;

    private void Awake()
    {
        _defaultMessage = _messageLabel.text;
        _volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(VolumeKey, 1f));
        _isMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
        ApplyVolume();
    }

    private void OnEnable()
    {
        _openButton.onClick.AddListener(Open);
        _resumeButton.onClick.AddListener(OnResumeClicked);
        _muteButton.onClick.AddListener(OnMuteClicked);
        _volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
        _fullScreenToggle.onValueChanged.AddListener(OnFullScreenToggleChanged);
        _fullScreenArea.Pressed += OnFullScreenAreaPressed;
        _signOutButton.onClick.AddListener(OnSignOutClicked);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Toggle();
        }

        if (!IsOpen)
        {
            return;
        }

        // 브라우저나 운영체제가 전체 화면을 바꿀 수 있어 실제 상태를 따라간다.
        ShowFullScreen(Screen.fullScreen);

        if (_isSigningOut)
        {
            FollowSignOut();
        }
    }

    private void OnDisable()
    {
        _openButton.onClick.RemoveListener(Open);
        _resumeButton.onClick.RemoveListener(OnResumeClicked);
        _muteButton.onClick.RemoveListener(OnMuteClicked);
        _volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderChanged);
        _fullScreenToggle.onValueChanged.RemoveListener(OnFullScreenToggleChanged);
        _fullScreenArea.Pressed -= OnFullScreenAreaPressed;
        _signOutButton.onClick.RemoveListener(OnSignOutClicked);
        Close();
    }

    // 로그인 없이 연 판에서는 부르지 않는다.
    public void Begin(AuthSession session)
    {
        _session = session;
    }

    private void Toggle()
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        Open();
    }

    // 카드를 고르느라 이미 멈춘 판일 수 있어, 닫을 때 열기 전의 빠르기로 되돌린다.
    private void Open()
    {
        _timeScaleBeforeOpen = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        SoundPlayer.Instance.PlayClick();
        _canLeaveUnsaved = false;
        _messageLabel.text = _defaultMessage;
        ShowFullScreen(Screen.fullScreen);
        _window.SetActive(true);
        // 뒤에 남은 상점 단추가 엔터를 받지 않게 한다.
        _resumeButton.Select();
    }

    private void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        _isSigningOut = false;
        _signOutButton.interactable = true;
        _window.SetActive(false);
        Time.timeScale = _timeScaleBeforeOpen;
        AudioListener.pause = false;
        PlayerPrefs.Save();

        // 게임을 끄는 중에는 이벤트 시스템이 먼저 사라질 수 있다.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void OnResumeClicked()
    {
        SoundPlayer.Instance.PlayClick();
        Close();
    }

    private void OnVolumeSliderChanged(float ratio)
    {
        PlayerPrefs.SetFloat(VolumeKey, ratio);
        ApplyVolume();
    }

    private void OnMuteClicked()
    {
        _isMuted = !_isMuted;
        PlayerPrefs.SetInt(MutedKey, _isMuted ? 1 : 0);
        ApplyVolume();
        SoundPlayer.Instance.PlayClick();
    }

    // 무음이어도 막대는 고른 크기를 그대로 보여 준다.
    private void ApplyVolume()
    {
        AudioListener.volume = _isMuted ? 0f : _volumeSlider.value;
        _volumeLabel.text = $"{Mathf.RoundToInt(_volumeSlider.value * PercentPerRatio)}%";
        _muteButton.image.sprite = _isMuted ? _offPlate : _onPlate;
        _muteLabel.text = _isMuted ? "무음" : "소리";
    }

    // 색을 구별하기 어려워도 알아보게 글로도 적는다.
    private void ShowFullScreen(bool isOn)
    {
        _fullScreenToggle.SetIsOnWithoutNotify(isOn);
        _fullScreenPlate.sprite = isOn ? _onPlate : _offPlate;
        _fullScreenLabel.text = isOn ? "켜짐" : "꺼짐";
    }

    // 웹은 요청을 다음 입력까지 미루므로, 누를 때 요청해야 뗄 때 바로 켜진다.
    private void OnFullScreenAreaPressed()
    {
        SoundPlayer.Instance.PlayClick();
        Screen.fullScreen = !Screen.fullScreen;
    }

    // 마우스는 누를 때 이미 바꿨으므로 뗄 때 오는 알림은 버린다. 키보드로 켤 때만 여기서 바꾼다.
    private void OnFullScreenToggleChanged(bool isOn)
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !pointer.press.wasReleasedThisFrame)
        {
            Screen.fullScreen = isOn;
        }
    }

    // 로그인 정보를 지우면 더 저장할 수 없으므로 마지막 저장이 끝난 뒤에 나간다.
    private void OnSignOutClicked()
    {
        SoundPlayer.Instance.PlayClick();

        if (_canLeaveUnsaved)
        {
            Leave();
            return;
        }

        _isSigningOut = true;
        _signOutButton.interactable = false;
        _messageLabel.text = "저장 중…";
    }

    private void FollowSignOut()
    {
        if (_saver.IsSettled)
        {
            Leave();
            return;
        }

        if (_saver.Status != SaveStatus.Failed)
        {
            return;
        }

        _isSigningOut = false;
        _canLeaveUnsaved = true;
        _signOutButton.interactable = true;
        _messageLabel.text = "저장에 실패했습니다.\n한 번 더 누르면 저장하지 않고 로그아웃합니다.";
    }

    // 장면을 다시 열면 출입증 화면부터 시작한다.
    private void Leave()
    {
        Close();
        _session?.SignOut();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
