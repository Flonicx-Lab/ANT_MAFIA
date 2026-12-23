using System;

// 서버 요청이 실패한 이유를 입력 거절과 연결 실패로 구분해 전달한다.
public class RequestException : Exception
{
    public string Code { get; }
    public bool IsConnectionFailure { get; }

    public RequestException(string code, bool isConnectionFailure, string message) : base(message)
    {
        Code = code;
        IsConnectionFailure = isConnectionFailure;
    }
}
