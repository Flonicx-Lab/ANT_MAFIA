using System;

// 능력과 등급으로 효과 값이 정해지는 카드 한 장이다.
public readonly struct Card
{
    // 서버 기획표에 카드 표가 없어 코드 상수로 둔다. 등급 번호(일반, 희귀, 전설) 순서다.
    private static readonly decimal[] s_bulkContractRates = { 0.05m, 0.10m, 0.20m };
    private static readonly decimal[] s_mightRates = { 0.025m, 0.05m, 0.10m };
    private static readonly decimal[] s_goldenLoadChances = { 0.05m, 0.10m, 0.20m };

    public CardAbility Ability { get; }
    public AntGrade Grade { get; }

    // 단체 계약은 조각 매입가, 괴력은 군단 근력의 늘어나는 비율이고 황금 짐은 조각값이 2배가 될 확률이다.
    public decimal Rate => Ability switch
    {
        CardAbility.BulkContract => s_bulkContractRates[(int)Grade],
        CardAbility.Might => s_mightRates[(int)Grade],
        _ => s_goldenLoadChances[(int)Grade],
    };

    public Card(CardAbility ability, AntGrade grade)
    {
        if (ability == CardAbility.None || !Enum.IsDefined(typeof(CardAbility), ability))
        {
            throw new ArgumentException($"카드에 쓸 수 없는 능력입니다: {ability}", nameof(ability));
        }

        if (!Enum.IsDefined(typeof(AntGrade), grade))
        {
            throw new ArgumentException($"카드에 쓸 수 없는 등급입니다: {grade}", nameof(grade));
        }

        Ability = ability;
        Grade = grade;
    }
}
