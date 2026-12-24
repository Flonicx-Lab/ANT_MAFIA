using UnityEngine;

// 카드 스물세 장의 이름과 효과, 액티브와 진화 여부, 시너지의 이름이다.
public static class CardGuide
{
    private static readonly string[] s_names = // CardKind 순서다
    {
        "단체 돌격", "낙하 습격", "조각 새총", "땅굴", "지휘", "도미노",
        "야근 수당", "굶주린 턱", "황금 조각", "삽질", "충성", "괴력",
        "끝없는 행렬", "개미 비", "황금 대포", "땅굴 그물", "일사불란", "연쇄 강탈",
        "집중 공격", "웃돈 거래", "호루라기", "응급 처치", "뒷거래"
    };

    private static readonly string[] s_effects = // CardKind 순서다. 두 줄까지 쓰고 숫자만 <b>로 감싼다
    {
        "<b>12초</b>마다 <b>3초</b>간\n이동 속도 <b>+100%</b>",
        "<b>10초</b>마다 개미 떼 낙하\n장물 크게 깨물기",
        "<b>8초</b>마다\n개미굴로 조각 발사",
        "<b>15초</b>마다 <b>5초</b>간\n장물 옆 작은 굴 생성",
        "<b>10초</b>마다 간부 한 조\n<b>4초</b>간 깨무는 속도 <b>+50%</b>",
        "통째로 들 때\n옆 장물 파손",
        "이동 속도 <b>+10%</b>",
        "깨무는 시간 <b>-10%</b>",
        "<b>10%</b> 확률로\n조각 판매가 <b>3배</b>",
        "개미굴 입장 속도\n초당 <b>+1마리</b>",
        "총공격 힘 <b>+10%</b>",
        "통째로 드는 힘 <b>+20%</b>",
        "단체 돌격 계속 유지\n이동 속도 <b>+150%</b>",
        "<b>10초</b>마다 모든 장물에\n개미 떼 낙하",
        "새총 조각\n판매가 <b>3배</b>",
        "모든 장물 옆\n작은 굴 상시 유지",
        "지휘가\n모든 간부 조에 적용",
        "도미노로 파손된 장물\n통째로 들기 가능",
        "<b>8초</b>간 가장 큰 장물\n깨무는 속도 <b>2배</b>",
        "<b>10초</b>간\n조각 판매가 <b>2배</b>",
        "<b>5초</b>간 이동 속도,\n깨무는 속도 <b>+50%</b>",
        "총공격에 졌을 때\n회복 시간 <b>-50%</b>",
        "상납금 <b>-20%</b>"
    };

    private static readonly string[] s_synergies = { "슈거 러시", "떡고물", "지진", "금 간 자리" }; // SynergyKind 순서다

    // 고르면 바로 터지는 카드다. 나머지는 모두 패시브다.
    public static bool IsActive(CardKind kind) => CardDeck.IsActive(kind);

    public static bool IsEvolution(CardKind kind) => CardDeck.IsEvolution(kind);

    public static string DescribeGroup(CardKind kind)
    {
        if (IsActive(kind))
        {
            return "즉시발동";
        }

        return IsEvolution(kind) ? "패시브 · 진화" : "패시브";
    }

    public static string FindName(CardKind kind) => s_names[(int)kind];

    public static string FindName(SynergyKind kind) => s_synergies[(int)kind];

    // 숫자만 굵게 하고 numberColor로 칠한다.
    public static string Describe(CardKind kind, Color numberColor)
    {
        return s_effects[(int)kind]
            .Replace("<b>", $"<b><color=#{ColorUtility.ToHtmlStringRGB(numberColor)}>")
            .Replace("</b>", "</color></b>");
    }
}
