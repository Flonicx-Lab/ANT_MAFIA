using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

// 계정의 로그인 상태를 유지하고 그 권한으로 서버에 요청한다.
public class AuthSession
{
    private const string ServerUrl = "https://dufxbgbanwzpomtwklat.supabase.co";

    // 공개해도 되는 키다. 데이터 보호는 서버의 행 수준 보안이 맡는다.
    private const string PublishableKey = "sb_publishable_f2auK3okx7vVG5lPamXJ6A_2JNlcgVk";
    private const string RefreshTokenKey = "AuthRefreshToken";
    private const int RequestTimeout = 10;
    private const int FirstServerErrorStatus = 500;
    private const string ExpiredTokenCode = "PGRST303";

    private string _accessToken;

    public bool IsSignedIn => _accessToken != null;

    public async Awaitable SignUpAsync(string email, string password, CancellationToken cancellationToken)
    {
        await AuthenticateAsync("signup", new { email, password }, cancellationToken);
    }

    public async Awaitable SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        await AuthenticateAsync("token?grant_type=password", new { email, password }, cancellationToken);
    }

    // 저장된 로그인이 없거나 만료됐으면 로그아웃 상태로 남는다. 연결 실패는 만료로 보지 않고 위로 넘긴다.
    public async Awaitable RestoreAsync(CancellationToken cancellationToken)
    {
        string refreshToken = PlayerPrefs.GetString(RefreshTokenKey);
        if (IsSignedIn || string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        try
        {
            await AuthenticateAsync(
                "token?grant_type=refresh_token", new { refresh_token = refreshToken }, cancellationToken);
        }
        catch (RequestException exception) when (!exception.IsConnectionFailure)
        {
            PlayerPrefs.DeleteKey(RefreshTokenKey);
            PlayerPrefs.Save();
        }
    }

    // 이 기기의 로그인 정보만 지운다. 다음 입장은 이메일과 비밀번호를 다시 묻는다.
    public void SignOut()
    {
        _accessToken = null;
        PlayerPrefs.DeleteKey(RefreshTokenKey);
        PlayerPrefs.Save();
    }

    // 다시 시도하는 화면에 오래 머물면 로그인 정보가 만료되므로, 읽기도 한 번 새로 받고 다시 보낸다.
    public async Awaitable<string> GetAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            return await SendGetAsync(path, cancellationToken);
        }
        catch (RequestException exception) when (exception.Code == ExpiredTokenCode)
        {
            await RefreshAsync(cancellationToken);
            return await SendGetAsync(path, cancellationToken);
        }
    }

    // 저장 요청과 서버 함수 호출에 쓴다. 서버가 처리했다는 응답이 오면 응답 본문을 돌려준다.
    // 로그인 정보가 만료됐으면 저장해 둔 갱신 정보로 한 번 새로 받고 다시 보낸다. preferHeader가 null이면 보내지 않는다.
    public async Awaitable<string> PostAsync(
        string path, string jsonBody, string preferHeader, CancellationToken cancellationToken)
    {
        try
        {
            return await SendPostAsync(path, jsonBody, preferHeader, cancellationToken);
        }
        catch (RequestException exception) when (exception.Code == ExpiredTokenCode)
        {
            await RefreshAsync(cancellationToken);
            return await SendPostAsync(path, jsonBody, preferHeader, cancellationToken);
        }
    }

    private async Awaitable RefreshAsync(CancellationToken cancellationToken)
    {
        await AuthenticateAsync(
            "token?grant_type=refresh_token",
            new { refresh_token = PlayerPrefs.GetString(RefreshTokenKey) },
            cancellationToken);
    }

    private async Awaitable<string> SendGetAsync(string path, CancellationToken cancellationToken)
    {
        using var request = UnityWebRequest.Get($"{ServerUrl}/rest/v1/{path}");
        request.SetRequestHeader("Authorization", $"Bearer {_accessToken}");
        return await SendAsync(request, cancellationToken);
    }

    private async Awaitable<string> SendPostAsync(
        string path, string jsonBody, string preferHeader, CancellationToken cancellationToken)
    {
        using var request = new UnityWebRequest($"{ServerUrl}/rest/v1/{path}", UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Authorization", $"Bearer {_accessToken}");
        request.SetRequestHeader("Content-Type", "application/json");
        if (preferHeader != null)
        {
            request.SetRequestHeader("Prefer", preferHeader);
        }

        return await SendAsync(request, cancellationToken);
    }

    private async Awaitable AuthenticateAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var request = new UnityWebRequest($"{ServerUrl}/auth/v1/{path}", UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body)));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        string responseText = await SendAsync(request, cancellationToken);
        var response = JObject.Parse(responseText);
        string accessToken = (string)response["access_token"];
        if (accessToken == null)
        {
            // 서버의 이메일 인증이 켜져 있으면 가입에 성공해도 로그인 정보가 오지 않는다.
            throw new RequestException("email_not_confirmed", false, "이메일 인증이 끝나지 않았습니다.");
        }

        _accessToken = accessToken;
        PlayerPrefs.SetString(RefreshTokenKey, (string)response["refresh_token"]);
        PlayerPrefs.Save();
    }

    private static async Awaitable<string> SendAsync(UnityWebRequest request, CancellationToken cancellationToken)
    {
        request.timeout = RequestTimeout;
        request.SetRequestHeader("apikey", PublishableKey);
        await Awaitable.FromAsyncOperation(request.SendWebRequest(), cancellationToken);

        if (request.result == UnityWebRequest.Result.Success)
        {
            return request.downloadHandler.text;
        }

        bool isConnectionFailure = request.result != UnityWebRequest.Result.ProtocolError
            || request.responseCode >= FirstServerErrorStatus;
        string code = isConnectionFailure ? null : FindErrorCode(request.downloadHandler.text);
        throw new RequestException(code, isConnectionFailure, $"서버 요청 실패({request.responseCode}): {request.error}");
    }

    private static string FindErrorCode(string responseText)
    {
        try
        {
            var response = JObject.Parse(responseText);
            return (string)(response["error_code"] ?? response["code"]);
        }
        catch (JsonException)
        {
            // 중간 서버가 JSON이 아닌 오류 화면을 보낼 수 있다. 이때는 코드 없이 거절로 처리한다.
            return null;
        }
    }
}
