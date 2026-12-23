// 판 끝을 서버에 알려 기록을 확정했는지 구분한다.
public enum FinishStatus
{
    None = 0,
    Sending,
    Finished,
    Failed,
}
