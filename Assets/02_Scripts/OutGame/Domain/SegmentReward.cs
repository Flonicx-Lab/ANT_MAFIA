// 자동차와 지구 단계에서 진입 때 모자란 근력을 구간으로 나누고, 구간을 넘을 때마다 방침 효과를 한 번씩 주며, 지구에서 열린 작전의 효과를 한 번씩 준다.
public class SegmentReward
{
    private const int CarStageIndex = 3;
    private const int EarthStageIndex = 4;
    private const decimal ProfitSaleRate = 0.05m;
    private const decimal BreakthroughStrength = 2m;
    private const decimal ContractSaleRate = 0.15m;
    private const decimal MobilizationStrength = 4m;

    // 지구 진입 때 작전 하나가 열리고, 세 번째 구간(60% 수박 지원)을 넘으면 하나가 더 열린다.
    private const int SecondOperationSegment = 3;

    // 진입 때 모자란 근력 가운데 채운 비율이다. 자동차의 100%는 효과 없이 집결만 연다.
    private static readonly decimal[] s_carThresholds = { 0.25m, 0.50m, 0.75m };
    private static readonly decimal[] s_earthThresholds = { 0.20m, 0.40m, 0.60m, 0.80m };
    private static readonly decimal[] s_noThresholds = { };

    public bool IsStarted { get; private set; }

    // 카드를 고르고 줌이 끝난 뒤 처음 잰 군단 근력이다.
    public decimal StartStrength { get; private set; }
    public int ProfitCount { get; private set; }
    public int BreakthroughCount { get; private set; }
    public int ContractCount { get; private set; }
    public int MobilizationCount { get; private set; }
    public HirePolicy Policy { get; private set; }

    // 마지막으로 넘은 구간의 효과다. 아직 넘지 않았거나 복원한 직후에는 None이다.
    public SegmentEffect LastEffect { get; private set; }
    public int LiftedCount => ProfitCount + BreakthroughCount;
    // 수익 지원과 특별 계약은 서로 곱하지 않고 같은 괄호 안에서 더한다.
    public decimal SaleMultiplier => 1m + (ProfitSaleRate * ProfitCount) + (ContractSaleRate * ContractCount);
    public decimal StrengthBonus => (BreakthroughStrength * BreakthroughCount) + (MobilizationStrength * MobilizationCount);

    public SegmentReward()
    {
    }

    // 저장된 구간 진행에서 이어 간다. 넘은 구간마다 효과를 하나씩 받았으므로 넘은 수는 두 횟수의 합이다.
    public SegmentReward(decimal startStrength, int profitCount, int breakthroughCount)
    {
        IsStarted = true;
        StartStrength = startStrength;
        ProfitCount = profitCount;
        BreakthroughCount = breakthroughCount;
    }

    public static bool IsPolicyUnlocked(int stageIndex) => stageIndex >= CarStageIndex;

    public static int CountSegments(int stageIndex) => GetThresholds(stageIndex).Length;

    public SegmentEffect CalculateNextEffect() => ResolveEffect(LiftedCount + 1);

    public void SetPolicy(HirePolicy policy) => Policy = policy;

    // 열린 횟수는 넘은 구간 수로 정해지므로 저장하지 않는다. 진입 근력을 재기 전에는 열리지 않는다.
    public int CountAvailableOperations(int stageIndex)
    {
        if (stageIndex != EarthStageIndex || !IsStarted)
        {
            return 0;
        }

        int openedCount = LiftedCount >= SecondOperationSegment ? 2 : 1;

        return openedCount - ContractCount - MobilizationCount;
    }

    // 자동차의 마지막 바퀴는 효과 없이 목표 근력을 채우면 들린다.
    public bool HasLiftedLastWheel(int stageIndex, decimal totalStrength, decimal requiredStrength)
    {
        return stageIndex == CarStageIndex
            && LiftedCount == s_carThresholds.Length
            && totalStrength >= requiredStrength;
    }

    public int CountLiftedWheels(int stageIndex, decimal totalStrength, decimal requiredStrength)
    {
        if (stageIndex != CarStageIndex)
        {
            return 0;
        }

        return HasLiftedLastWheel(stageIndex, totalStrength, requiredStrength) ? LiftedCount + 1 : LiftedCount;
    }

    // 총력 동원 근력은 StrengthBonus에 들어가므로 다음 Apply의 구간 판정에 그대로 반영된다.
    public CommandFailure Operate(int stageIndex, EarthOperation operation)
    {
        if (CountAvailableOperations(stageIndex) <= 0)
        {
            return CommandFailure.OperationUnavailable;
        }

        if (operation == EarthOperation.SpecialContract)
        {
            ContractCount++;
        }
        else if (operation == EarthOperation.TotalMobilization)
        {
            MobilizationCount++;
        }
        else
        {
            return CommandFailure.OperationUnavailable;
        }

        return CommandFailure.None;
    }

    // 총근력에는 이미 받은 돌파 효과가 들어 있다. 돌파 효과로 다음 구간을 넘으면 같은 호출에서 이어 넘긴다.
    public int Apply(int stageIndex, decimal totalStrength, decimal requiredStrength)
    {
        decimal[] thresholds = GetThresholds(stageIndex);

        if (thresholds.Length == 0)
        {
            return 0;
        }

        if (!IsStarted)
        {
            IsStarted = true;
            StartStrength = totalStrength;
        }

        decimal strengthBeforeBonus = totalStrength - StrengthBonus;
        int liftedBefore = LiftedCount;

        while (LiftedCount < thresholds.Length
            && CalculateProgress(strengthBeforeBonus + StrengthBonus, requiredStrength) >= thresholds[LiftedCount])
        {
            Lift();
        }

        return LiftedCount - liftedBefore;
    }

    // 단계가 바뀌면 구간과 효과는 새 표적에서 다시 시작하고 방침은 그대로 둔다.
    public void Reset()
    {
        IsStarted = false;
        StartStrength = 0m;
        ProfitCount = 0;
        BreakthroughCount = 0;
        ContractCount = 0;
        MobilizationCount = 0;
        LastEffect = SegmentEffect.None;
    }

    public SegmentReward Copy()
    {
        SegmentReward copy = IsStarted ? new SegmentReward(StartStrength, ProfitCount, BreakthroughCount) : new SegmentReward();
        copy.Policy = Policy;
        copy.LastEffect = LastEffect;
        copy.ContractCount = ContractCount;
        copy.MobilizationCount = MobilizationCount;

        return copy;
    }

    private static decimal[] GetThresholds(int stageIndex) => stageIndex switch
    {
        CarStageIndex => s_carThresholds,
        EarthStageIndex => s_earthThresholds,
        _ => s_noThresholds,
    };

    // 진입 때 이미 목표 이상이면 모자란 근력이 없으므로 모든 구간을 넘은 것으로 본다.
    private decimal CalculateProgress(decimal strength, decimal requiredStrength)
    {
        decimal shortage = requiredStrength - StartStrength;

        return shortage <= 0m ? 1m : (strength - StartStrength) / shortage;
    }

    private void Lift()
    {
        LastEffect = ResolveEffect(LiftedCount + 1);

        if (LastEffect == SegmentEffect.Profit)
        {
            ProfitCount++;
        }
        else
        {
            BreakthroughCount++;
        }
    }

    // 균형은 홀수 구간에 수익, 짝수 구간에 돌파를 준다. 구간 번호는 1부터 센다.
    private SegmentEffect ResolveEffect(int segmentNumber) => Policy switch
    {
        HirePolicy.Profit => SegmentEffect.Profit,
        HirePolicy.Breakthrough => SegmentEffect.Breakthrough,
        _ => segmentNumber % 2 == 1 ? SegmentEffect.Profit : SegmentEffect.Breakthrough,
    };
}
