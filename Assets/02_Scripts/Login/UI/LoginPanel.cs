using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출입증 화면에서 계정을 확인하고, 이어 갈 판이나 새 판을 열어 입장시킨다.
public class LoginPanel : MonoBehaviour
{
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private Button _signUpButton;
    [SerializeField] private Button _signInButton;
    [SerializeField] private Button _retryButton;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private HeistScreen _heistScreen;
    [SerializeField] private RecordManager _finisher;
    [SerializeField] private ResultPanel _result;
    [SerializeField] private PauseMenu _pause;
    [SerializeField] private DoorEntry _entry;

    private AuthSession _session;
    private GameConfigRepository _configRepository;
    private HeistProgressRepository _progressRepository;
    private RunRecordRepository _recordRepository;

    private void Awake()
    {
        _session = new AuthSession();
        _configRepository = new GameConfigRepository(_session);
        _progressRepository = new HeistProgressRepository(_session);
        _recordRepository = new RunRecordRepository(_session);
    }

    private void OnEnable()
    {
        _signUpButton.onClick.AddListener(OnSignUpClicked);
        _signInButton.onClick.AddListener(OnSignInClicked);
        _retryButton.onClick.AddListener(OnRetryClicked);
        _emailInput.onSubmit.AddListener(OnInputSubmitted);
        _passwordInput.onSubmit.AddListener(OnInputSubmitted);
    }

    private async void Start()
    {
        SoundPlayer.Instance.BeginLogin();
        await EnterAsync(() => _session.RestoreAsync(destroyCancellationToken));
    }

    private void OnDisable()
    {
        _signUpButton.onClick.RemoveListener(OnSignUpClicked);
        _signInButton.onClick.RemoveListener(OnSignInClicked);
        _retryButton.onClick.RemoveListener(OnRetryClicked);
        _emailInput.onSubmit.RemoveListener(OnInputSubmitted);
        _passwordInput.onSubmit.RemoveListener(OnInputSubmitted);
    }

    private async void OnSignUpClicked()
    {
        SoundPlayer.Instance.PlayClick();
        await EnterAsync(() =>
            _session.SignUpAsync(_emailInput.text, _passwordInput.text, destroyCancellationToken));
    }

    private async void OnSignInClicked()
    {
        SoundPlayer.Instance.PlayClick();
        await EnterAsync(() =>
            _session.SignInAsync(_emailInput.text, _passwordInput.text, destroyCancellationToken));
    }

    // 입력칸에서 누른 엔터다. 단추에 옮겨 간 뒤의 엔터는 그 단추가 스스로 받는다.
    private void OnInputSubmitted(string text) => OnSignInClicked();

    private async void OnRetryClicked()
    {
        SoundPlayer.Instance.PlayClick();
        await EnterAsync(() => _session.RestoreAsync(destroyCancellationToken));
    }

    private async Awaitable EnterAsync(Func<Awaitable> authenticate)
    {
        ApplyBusy(true);
        _retryButton.gameObject.SetActive(false);
        bool isAuthenticated = false;

        try
        {
            _messageLabel.text = "로그인 중…";
            await authenticate();
            isAuthenticated = true;
            if (_session.IsSignedIn)
            {
                _entry.Begin();
                await OpenRunAsync();
                return;
            }

            _messageLabel.text = "이메일과 비밀번호를 입력해 주세요.";
        }
        catch (OperationCanceledException)
        {
            // 화면이 파괴되어 멈춘 것이므로 더 표시할 곳이 없다.
            return;
        }
        catch (RequestException exception)
        {
            // 앞선 로그인이 남아 있어도 이번 가입이나 로그인이 거절될 수 있다.
            bool isRunFailure = isAuthenticated && !exception.IsConnectionFailure;
            _messageLabel.text = isRunFailure
                ? "게임을 불러오지 못했습니다. 다시 시도해 주세요."
                : GetFailureMessage(exception);
            _retryButton.gameObject.SetActive(_session.IsSignedIn || exception.IsConnectionFailure);
        }
        catch (InvalidDataException exception)
        {
            Debug.LogError($"서버 자료를 쓸 수 없습니다. 기획표를 확인하세요. {exception.Message}", this);
            _messageLabel.text = "서버 데이터 오류로 접속할 수 없습니다.";
            _retryButton.gameObject.SetActive(true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Debug.LogError($"입장 중 예상하지 못한 오류가 났습니다. {exception}", this);
            _messageLabel.text = "알 수 없는 오류가 발생했습니다. 다시 시도해 주세요.";
            _retryButton.gameObject.SetActive(true);
        }

        _entry.Cancel();
        ApplyBusy(false);
        SelectNextInput();
    }

    // 요청하는 동안 꺼진 칸은 고른 표시를 잃으므로, 마우스 없이 이어서 칠 자리를 다시 고른다.
    private void SelectNextInput()
    {
        if (_session.IsSignedIn)
        {
            _retryButton.Select();
            return;
        }

        TMP_InputField input = string.IsNullOrEmpty(_emailInput.text) ? _emailInput : _passwordInput;
        input.Select();
    }

    // 새 판의 시계는 가격표를 받고 빗장까지 풀린 뒤, 어두워지기 바로 앞에 시작한다.
    private async Awaitable OpenRunAsync()
    {
        _messageLabel.text = "저장 데이터를 불러오는 중…";
        (HeistSnapshot snapshot, int version) = await _progressRepository.LoadAsync(destroyCancellationToken);

        _messageLabel.text = "게임 데이터를 불러오는 중…";
        GameConfig config = snapshot == null
            ? await _configRepository.LoadLatestAsync(destroyCancellationToken)
            : await _configRepository.LoadAsync(version, destroyCancellationToken);

        await _entry.WaitUnboltedAsync(destroyCancellationToken);

        if (snapshot == null)
        {
            await _recordRepository.BeginAsync(destroyCancellationToken);
        }

        await _entry.DarkenAsync(destroyCancellationToken);
        _finisher.Begin(_recordRepository);
        _result.Begin(_recordRepository, _session);
        _pause.Begin(_session);
        _heistScreen.Begin(config, snapshot, _progressRepository);
        gameObject.SetActive(false);
    }

    private void ApplyBusy(bool isBusy)
    {
        _emailInput.interactable = !isBusy;
        _passwordInput.interactable = !isBusy;
        _signUpButton.interactable = !isBusy;
        _signInButton.interactable = !isBusy;
    }

    private static string GetFailureMessage(RequestException exception)
    {
        if (exception.IsConnectionFailure)
        {
            return "서버에 연결할 수 없습니다. 인터넷 연결을 확인해 주세요.";
        }

        return exception.Code switch
        {
            "invalid_credentials" => "이메일 또는 비밀번호가 올바르지 않습니다.",
            "user_already_exists" => "이미 가입된 이메일입니다. 로그인해 주세요.",
            "weak_password" => "비밀번호가 너무 짧거나 쉽습니다.",
            "email_address_invalid" => "사용할 수 없는 이메일입니다.",
            "validation_failed" => "이메일과 비밀번호를 다시 확인해 주세요.",
            "email_not_confirmed" => "이메일 인증을 완료한 후 로그인해 주세요.",
            "over_request_rate_limit" => "요청이 너무 많습니다. 잠시 후 다시 시도해 주세요.",
            "over_email_send_rate_limit" => "인증 메일을 보낼 수 없습니다. 잠시 후 다시 시도해 주세요.",
            _ => "요청을 처리할 수 없습니다. 다시 로그인해 주세요."
        };
    }
}
