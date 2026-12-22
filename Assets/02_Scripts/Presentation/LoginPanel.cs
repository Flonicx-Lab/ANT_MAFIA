using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출입증 화면에서 계정을 확인하고 기획표를 받아 입장시킨다.
public class LoginPanel : MonoBehaviour
{
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private Button _signUpButton;
    [SerializeField] private Button _signInButton;
    [SerializeField] private Button _retryButton;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private RunDirector _director;
    [SerializeField] private ProgressSaver _saver;
    [SerializeField] private RunFinisher _finisher;
    [SerializeField] private ResultPanel _resultPanel;

    private AuthSession _session;
    private GameConfigRepository _configRepository;
    private ProgressRepository _progressRepository;
    private RunRecordRepository _recordRepository;

    private void Awake()
    {
        _session = new AuthSession();
        _configRepository = new GameConfigRepository(_session);
        _progressRepository = new ProgressRepository(_session);
        _recordRepository = new RunRecordRepository(_session);
    }

    private void OnEnable()
    {
        _signUpButton.onClick.AddListener(OnSignUpClicked);
        _signInButton.onClick.AddListener(OnSignInClicked);
        _retryButton.onClick.AddListener(OnRetryClicked);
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
                await LoadConfigAsync();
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
            _messageLabel.text = GetFailureMessage(exception);
            _retryButton.gameObject.SetActive(exception.IsConnectionFailure);
        }
        catch (InvalidDataException exception)
        {
            Debug.LogError($"서버 자료를 쓸 수 없습니다. 기획표와 저장된 진행을 확인하세요. {exception.Message}", this);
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
    }

    private async Awaitable LoadConfigAsync()
    {
        _messageLabel.text = "가격표를 불러오는 중…";
        GameConfig config = await _configRepository.LoadLatestAsync(destroyCancellationToken);

        // 진행을 못 불러오면 빈 판으로 시작하지 않는다. 새 판의 저장이 기존 기록을 덮기 때문이다.
        _messageLabel.text = "저장된 진행을 불러오는 중…";
        ProgressSnapshot snapshot = await _progressRepository.LoadAsync(destroyCancellationToken);

        // 걸린 시간은 서버 시계로 잰다. 시작 시각을 남기지 못하면 기록할 수 없으므로 새 판에 들어가지 않는다.
        if (snapshot == null)
        {
            _messageLabel.text = "새 판의 시작 시각을 남기는 중…";
            await _recordRepository.BeginAsync(destroyCancellationToken);
        }

        // 끝난 판을 불러오면 Begin 안에서 바로 판 끝을 알리므로, 저장과 기록 창구를 먼저 넘긴다.
        _saver.Begin(_progressRepository);
        _finisher.Begin(_recordRepository);
        _resultPanel.Begin(_recordRepository, _session);
        _director.Begin(config, snapshot);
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
