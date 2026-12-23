// 저장할 장물 하나의 종류와 남은 조각, 지정, 황금, 진짜 장물 여부다.
public class HeistLootSnapshot
{
    public LootKind Kind { get; set; }
    public int RemainingPieces { get; set; }
    public bool IsMarked { get; set; }
    public bool IsGolden { get; set; }
    public bool IsTreasure { get; set; }
}
