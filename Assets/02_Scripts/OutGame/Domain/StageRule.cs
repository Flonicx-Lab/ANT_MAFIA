// 표적 한 단계의 가격과 집결에 필요한 근력 기준을 담는다.
public readonly struct StageRule
{
    public decimal PiecePrice { get; }

    // 영입 한 번마다 영입가에 더해지는 양으로, 조각 단가의 배수다.
    public decimal HireCostGrowth { get; }
    public decimal RequiredStrength { get; }

    public StageRule(decimal piecePrice, decimal hireCostGrowth, decimal requiredStrength)
    {
        PiecePrice = piecePrice;
        HireCostGrowth = hireCostGrowth;
        RequiredStrength = requiredStrength;
    }
}
