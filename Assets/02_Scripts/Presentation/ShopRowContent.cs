// 상점 줄 하나에 지금 보일 글과 상태다. 비운 칸은 보이지 않는다.
public class ShopRowContent
{
    private static readonly string[] s_stageNames = { "식탁 구석", "식탁보", "정원", "거리", "밤하늘 언덕" };

    public string Name { get; set; }
    public string Detail { get; set; }

    // 이름과 아랫줄 대신 줄 가운데에 하나만 적는 글이다.
    public string Notice { get; set; }
    public string Tip { get; set; }
    public string CountText { get; set; }

    // 값이 없으면 PriceText를 보인다.
    public decimal? Cost { get; set; }
    public string PriceText { get; set; }
    public bool IsAffordable { get; set; }
    public bool IsLocked { get; set; }
    public bool IsAvailable { get; set; }

    public static string DescribeStageLock(int stageIndex) => $"{s_stageNames[stageIndex]}까지 넓히면 보인다";
}
