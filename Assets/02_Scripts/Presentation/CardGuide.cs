using UnityEngine;

// 카드 스물한 장의 이름과 효과, 액티브와 진화 여부, 시너지의 이름이다.
public static class CardGuide
{
    private static readonly string[] s_names = // CardKind 순서다
    {
        "단체 돌격", "낙하 습격", "조각 새총", "땅굴", "빗자루", "도미노",
        "야근 수당", "굶주린 턱", "황금 조각", "삽질", "뭉칫돈", "괴력",
        "끝없는 행렬", "개미 비", "황금 대포", "땅굴 그물", "돈 회오리", "연쇄 강탈",
        "집중 공격", "웃돈 거래", "호루라기"
    };

    private static readonly string[] s_effects = // CardKind 순서다. 두 줄까지 쓰고 숫자만 <b>로 감싼다
    {
        "<b>12초</b>마다 <b>3초</b> 동안\n모두 이동 속도 <b>2배</b>",
        "<b>10초</b>마다 개미 떼 낙하\n장물 크게 뜯기",
        "<b>8초</b>마다 조각을\n구멍으로 발사",
        "<b>15초</b>마다 장물 옆에\n작은 구멍 <b>5초</b> 열림",
        "<b>10초</b>마다\n바닥의 돈 모두 줍기",
        "통째로 들면\n옆 장물 파손",
        "이동 속도 <b>+10%</b>",
        "뜯는 시간 <b>-10%</b>",
        "<b>10%</b> 확률로\n조각 값 <b>3배</b>",
        "구멍에 들어가는 개미\n초당 <b>+1마리</b>",
        "줍는 돈 <b>+15%</b>",
        "통째로 드는 힘 <b>+20%</b>",
        "돌격 끊김 없음\n모두 이동 속도 <b>2배</b>",
        "<b>10초</b>마다\n모든 장물에 개미 떼 낙하",
        "쏜 조각 값\n모두 <b>3배</b>",
        "모든 장물 옆에\n작은 구멍 항상 열림",
        "바닥에 떨어진 돈\n즉시 줍기",
        "파손된 장물도\n바로 통째로 들기",
        "<b>8초</b> 동안 가장 큰 장물 집중\n뜯는 속도 <b>2배</b>",
        "<b>10초</b> 동안\n구멍에 든 조각 값 <b>2배</b>",
        "<b>5초</b> 동안 모두\n이동, 뜯는 속도 <b>1.5배</b>"
    };

    private static readonly string[] s_synergies = { "슈거 러시", "떡고물", "지진", "금 간 자리" }; // SynergyKind 순서다

    // 고르면 바로 터지는 카드다. 나머지는 모두 패시브다.
    public static bool IsActive(CardKind kind) => kind >= CardKind.AllOut;

    public static bool IsEvolution(CardKind kind) => kind >= CardKind.EndlessMarch && !IsActive(kind);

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
