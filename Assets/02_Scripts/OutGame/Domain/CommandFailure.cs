// 명령이 실패한 이유를 구분한다.
public enum CommandFailure
{
    None = 0,
    AlreadySettled = 1,
    InsufficientBalance = 2,
}
