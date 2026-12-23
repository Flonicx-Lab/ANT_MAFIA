// 훔치는 장물의 종류다. 값이 곧 가격표 장물 목록의 순번이다. 달까지는 열 수 있는 구역 번호이기도 하다.
public enum LootKind
{
    Sugar,
    Donut,
    Watermelon,
    Car,
    Moon,

    // 여기부터는 구역마다 하나씩 더 있는 물건이다. 순서가 제 구역의 순서다.
    Cheese,
    Wine,
    Hive,
    CashBag
}
