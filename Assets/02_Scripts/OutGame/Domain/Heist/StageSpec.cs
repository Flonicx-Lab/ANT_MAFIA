// 구역 하나를 차지하는 값과 잃는 개미 수, 놓는 칸, 편도 걷기 시간이다.
public class StageSpec
{
    public decimal ExpandCost { get; set; }

    // 돈 대신 힘으로 빼앗을 때 잃는 일개미 수다.
    public int SeizeAntCount { get; set; }
    public int Cells { get; set; }
    public double WalkSeconds { get; set; }
}
