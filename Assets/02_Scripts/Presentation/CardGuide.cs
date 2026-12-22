// 카드 스물한 장의 이름과 효과 한 문장, 종류와 시너지의 이름이다.
public static class CardGuide
{
    private const int CardsPerGroup = 6;

    private static readonly string[] s_names = // CardKind 순서다
    {
        "단체 돌격", "낙하 습격", "조각 새총", "땅굴", "빗자루", "도미노",
        "야근 수당", "굶주린 턱", "황금 조각", "삽질", "뭉칫돈", "괴력",
        "끝없는 행렬", "개미 비", "황금 대포", "땅굴 그물", "돈 회오리", "연쇄 강탈",
        "총공격", "웃돈 거래", "호루라기"
    };

    private static readonly string[] s_effects = // CardKind 순서다
    {
        "12초마다 모두가\n<b>3초 동안 두 배</b>로 달린다",
        "10초마다 개미 떼가 떨어져\n<b>장물을 크게</b> 뜯는다",
        "8초마다 조각을\n<b>구멍으로 바로</b> 쏜다",
        "15초마다 장물 옆에\n<b>작은 구멍</b>이 5초 열린다",
        "10초마다 바닥의 돈을\n<b>한 번에</b> 쓴다",
        "통째로 들면\n<b>옆 장물이 부서진다</b>",
        "걸음이 <b>10%</b> 빨라진다",
        "깨무는 시간이\n<b>10%</b> 줄어든다",
        "조각의 <b>10%</b>가\n<b>세 배</b> 값이 된다",
        "구멍에\n<b>1마리</b> 더 들어간다",
        "누가 줍든 주운 돈이\n<b>15%</b> 늘어난다",
        "들 수 있는 무게가\n<b>20%</b> 늘어난다",
        "돌격이 <b>멈추지 않는다</b>",
        "<b>놓인 장물마다</b>\n개미가 떨어진다",
        "쏜 조각이\n<b>모두 세 배</b> 값이 된다",
        "작은 구멍이\n<b>닫히지 않는다</b>",
        "돈이 <b>떨어지자마자</b>\n모인다",
        "부서진 장물도\n<b>곧바로 들린다</b>",
        "가장 큰 장물에 달려들어\n<b>8초 동안 두 배</b>로 깨문다",
        "<b>10초 동안</b> 구멍에 든\n조각이 <b>두 배</b> 값이다",
        "<b>5초 동안</b> 모두가\n<b>1.5배</b> 빨라진다"
    };

    private static readonly string[] s_synergies = { "슈거 러시", "떡고물", "지진", "금 간 자리" }; // SynergyKind 순서다

    private static readonly string[] s_groups = { "스킬", "짝", "진화", "즉시 발동" }; // CardGroup 순서다

    private static readonly string[] s_timings = // CardGroup 순서다
    {
        "저절로 계속 터진다", "늘 켜져 있다", "더 세게 계속 터진다", "지금 한 번 터진다"
    };

    // 액티브 세 장은 진화 다음 묶음의 번호를 쓴다.
    public static CardGroup FindGroup(CardKind kind) => (CardGroup)((int)kind / CardsPerGroup);

    public static string FindName(CardGroup group) => s_groups[(int)group];

    public static string DescribeTiming(CardGroup group) => s_timings[(int)group];

    public static string FindName(CardKind kind) => s_names[(int)kind];

    public static string FindName(SynergyKind kind) => s_synergies[(int)kind];

    public static string Describe(CardKind kind) => s_effects[(int)kind];
}
