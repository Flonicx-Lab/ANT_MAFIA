// 구역 하나를 차지하는 값과 주인의 힘, 놓는 칸, 편도 걷기 시간이다.
public class StageSpec
{
    public decimal ExpandCost { get; set; }

    // 총공격의 힘이 이보다 커야 반드시 이긴다.
    public int OwnerStrength { get; set; }
    public int Cells { get; set; }
    public double WalkSeconds { get; set; }
}
