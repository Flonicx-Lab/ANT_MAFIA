using System.Threading;
using UnityEngine;

// 지금 로그인한 계정을 들고, 화면의 가입, 로그인, 로그아웃 요청을 처리한다.
public class AccountManager
{
    public AccountManager()
    {
        Session = new AuthSession();
    }

    public bool IsSignedIn => Session.IsSignedIn;

    internal AuthSession Session { get; }

    public Awaitable RestoreAsync(CancellationToken cancellationToken) => Session.RestoreAsync(cancellationToken);

    public Awaitable SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        return Session.SignInAsync(email, password, cancellationToken);
    }

    public Awaitable SignUpAsync(string email, string password, CancellationToken cancellationToken)
    {
        return Session.SignUpAsync(email, password, cancellationToken);
    }

    public void SignOut() => Session.SignOut();
}
