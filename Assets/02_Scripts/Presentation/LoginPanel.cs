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
    [SerializeField] private RunFinisher _finisher;
    [SerializeField] private ResultPanel _result;
    [SerializeField] private PauseMenu _pause;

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
        await EnterAsync(() =>
            _session.SignUpAsync(_emailInput.text, _passwordInput.text, destroyCancellationToken));
    }

    private async void OnSignInClicked()
    {
        await EnterAsync(() =>
            _session.SignInAsync(_emailInput.text, _passwordInput.text, destroyCancellationToken));
    }

    // 입력칸에서 누른 엔터다. 단추에 옮겨 간 뒤의 엔터는 그 단추가 스스로 받는다.
    private void OnInputSubmitted(string text) => OnSignInClicked();

    private async void OnRetryClicked()
    {
        await EnterAsync(() => _session.RestoreAsync(destroyCancellationToken));
    }

    private async Awaitable EnterAsync(Func<Awaitable> authenticate)
    {
        ApplyBusy(true);
        _retryButton.gameObject.SetActive(false);

        try
        {
            _messageLabel.text = "출입증을 확인하는 중…";
            await authenticate();
            if (_session.IsSignedIn)
            {
                await OpenRunAsync();
                return;
            }

            _messageLabel.text = "이메일과 비밀번호를 입력하세요.";
        }
        catch (OperationCanceledException)
        {
            // 화면이 파괴되어 멈춘 것이므로 더 표시할 곳이 없다.
            return;
        }
        catch (ServerException exception)
        {
            // 로그인한 뒤의 실패는 진행을 읽거나 새 판을 여는 데서 났으므로 다시 시도할 수 있어야 한다.
            bool isAfterSignIn = _session.IsSignedIn && !exception.IsConnectionFailure;
            _messageLabel.text = isAfterSignIn
                ? "판을 열지 못했습니다. 다시 시도하세요."
                : GetFailureMessage(exception);
            _retryButton.gameObject.SetActive(_session.IsSignedIn || exception.IsConnectionFailure);
        }
        catch (InvalidDataException exception)
        {
            Debug.LogError($"서버 자료를 쓸 수 없습니다. 기획표를 확인하세요. {exception.Message}", this);
            _messageLabel.text = "서버 자료에 문제가 있어 입장할 수 없습니다.";
            _retryButton.gameObject.SetActive(true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Debug.LogError($"입장 중 예상하지 못한 오류가 났습니다. {exception}", this);
            _messageLabel.text = "예상하지 못한 오류가 났습니다. 다시 시도하세요.";
            _retryButton.gameObject.SetActive(true);
        }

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

    // 새 판의 시계는 가격표까지 받은 뒤, 판을 열기 바로 앞에 시작한다.
    private async Awaitable OpenRunAsync()
    {
        _messageLabel.text = "진행을 불러오는 중…";
        (HeistSnapshot snapshot, int version) = await _progressRepository.LoadAsync(destroyCancellationToken);

        _messageLabel.text = "가격표를 불러오는 중…";
        GameConfig config = snapshot == null
            ? await _configRepository.LoadLatestAsync(destroyCancellationToken)
            : await _configRepository.LoadAsync(version, destroyCancellationToken);

        if (snapshot == null)
        {
            await _recordRepository.BeginAsync(destroyCancellationToken);
        }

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

    private static string GetFailureMessage(ServerException exception)
    {
        if (exception.IsConnectionFailure)
        {
            return "서버에 연결하지 못했습니다. 인터넷을 확인하고 다시 시도하세요.";
        }

        return exception.Code switch
        {
            "invalid_credentials" => "이메일 또는 비밀번호가 맞지 않습니다.",
            "user_already_exists" => "이미 가입한 이메일입니다. 로그인하세요.",
            "weak_password" => "비밀번호가 너무 짧거나 쉽습니다.",
            "email_address_invalid" => "쓸 수 없는 이메일 주소입니다.",
            "validation_failed" => "이메일과 비밀번호를 올바르게 입력하세요.",
            "email_not_confirmed" => "메일로 받은 확인 링크를 누른 뒤 로그인하세요.",
            "over_request_rate_limit" => "요청이 많습니다. 잠시 뒤 다시 시도하세요.",
            "over_email_send_rate_limit" => "확인 메일을 더 보낼 수 없습니다. 잠시 뒤 다시 시도하세요.",
            _ => "요청이 거절됐습니다. 다시 로그인하세요."
        };
    }
}
