using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// 결산 신문의 기사와 동네 소식을 이 판의 기록으로 쓴다.
public static class NewsText
{
    private const int SecondsPerMinute = 60;
    private const int MinutesPerHour = 60;

    // Henchman 순서다. 모두 받침이 없어 「와」가 맞다. 받침이 있는 이름을 더하면 문장도 고친다.
    private static readonly string[] s_henchmanNames = { "파리", "사마귀", "바퀴벌레", "사슴벌레" };

    // LootKind 순서다. 달은 큰 기사라 비워 둔다. 한 단에 들어가도록 열한 자를 넘기지 않는다.
    private static readonly string[] s_briefs =
    {
        "설탕값 폭등", "도넛 가게 또 털려", "수박밭 텅 비어", "자동차 통째 실종", string.Empty,
        "치즈에 구멍만 남아", "포도주 도둑 기승", "벌집 잃은 벌 노숙", "빈 돈가방 발견"
    };

    // 걸린 시간은 서버가 기록을 확정한 뒤에만 안다. 그전이나 기록이 없는 판에서는 그 문장을 뺀다.
    public static string WriteArticle(RunNews news, RunRecord record)
    {
        var text = new StringBuilder("어젯밤 달이 통째로 사라졌다. ");
        text.Append($"목격자는 개미 {news.AntCount}마리를 봤다고 말했다. ");
        text.Append(DescribeAccomplices(news));

        if (record != null && record.IsRecorded)
        {
            text.Append($"범행은 {FormatSeconds(record.ClearSeconds.Value)} 만에 끝났다. ");
        }

        return text.Append("경찰은 믿지 않았다.").ToString();
    }

    // 두 단으로 나눠 적는다.
    public static string WriteBriefs(RunNews news)
    {
        var text = new StringBuilder();

        for (int i = 0; i < news.StolenKinds.Count; i++)
        {
            string gap = i % 2 == 0 ? "\n" : "<pos=50%>";
            text.Append(i == 0 ? string.Empty : gap).Append("- ").Append(s_briefs[(int)news.StolenKinds[i]]);
        }

        return text.ToString();
    }

    // 먼저 0.1초로 반올림해야 59.97초가 「60.0초」로 보이지 않는다.
    public static string FormatSeconds(decimal seconds)
    {
        decimal rounded = Math.Round(seconds, 1, MidpointRounding.AwayFromZero);
        int minutes = (int)(rounded / SecondsPerMinute);
        string rest = $"{minutes % MinutesPerHour}분 {rounded - (minutes * SecondsPerMinute):0.0}초";

        return minutes < MinutesPerHour ? rest : $"{minutes / MinutesPerHour}시간 {rest}";
    }

    private static string DescribeAccomplices(RunNews news)
    {
        IReadOnlyList<Henchman> accomplices = news.Accomplices;

        if (accomplices.Count == 0)
        {
            return "다른 공범은 없었다고 한다. ";
        }

        string link = accomplices.Count == 2 ? "와 " : ", ";
        string names = string.Join(link, accomplices.Select(henchman => s_henchmanNames[(int)henchman]));

        return news.IsWholeGang ? $"{names}까지 한패였다고 한다. " : $"{names}도 한패였다고 한다. ";
    }
}
