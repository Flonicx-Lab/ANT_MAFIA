// 랭킹 한 줄의 순위, 닉네임, 걸린 시간, 내 기록인지를 담는다.
public class RankingEntry
{
    public int Rank { get; }
    public string Nickname { get; }
    public decimal ClearSeconds { get; }
    public bool IsMine { get; }

    public RankingEntry(int rank, string nickname, decimal clearSeconds, bool isMine)
    {
        Rank = rank;
        Nickname = nickname;
        ClearSeconds = clearSeconds;
        IsMine = isMine;
    }
}
