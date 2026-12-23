// 자동 플레이어가 무엇을 사는지 고르는 방식이다.
public enum HeistPlayStyle
{
    Bottleneck,
    Cheapest,
    AntsOnly,
    // 부두목과 심부름꾼을 사서 수박에 두고, 손으로도 빈칸을 계속 채운다.
    KeepsFilling,
    // 막힌 곳을 뚫되, 돈이 모이기 전에 반드시 이길 힘이 되면 총공격으로 넓힌다.
    Attacks,
    // 막힌 곳을 뚫되, 구역마다 더 있는 물건도 열고 없을 때마다 놓는다.
    UsesSideLoots,
    // 막힌 곳을 뚫으며, 뜯거나 걷는 일이 막히면 간부 승진도 함께 견주어 싼 것부터 산다.
    Promotes,
    // 지금 막힌 곳을 푸는 것만 빼고 싼 것부터 산다.
    Misfits
}
