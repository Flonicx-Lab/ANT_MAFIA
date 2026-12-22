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

    // 이 장물의 조각을 물고 구멍까지 걷는 시간에 곱한다.
    public double PieceWeightRatio { get; set; }

    // 통째로 든 장물이 구멍을 지나며 구멍을 막는 시간이다.
    public double HoleBlockSeconds { get; set; }

    // 무거울수록 커서 들고 가는 시간이 길다.
    public double LiftWeightRatio { get; set; }

    // 이 구역부터 저절로 들린다. 구역으로는 풀리지 않는 장물은 null이다.
    public int? AutoLiftStageIndex { get; set; }
}
