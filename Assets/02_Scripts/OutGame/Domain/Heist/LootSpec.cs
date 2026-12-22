// 장물 하나의 값과 크기다.
public class LootSpec
{
    public decimal OpenCost { get; set; }
    public decimal PlaceCost { get; set; }
    public int Cells { get; set; }
    public int Pieces { get; set; }
    public decimal PiecePrice { get; set; }
    public double BiteSeconds { get; set; }
    public int BiteSpots { get; set; }
}
