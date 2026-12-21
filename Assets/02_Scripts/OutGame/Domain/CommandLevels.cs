using System;
using System.IO;

// 지휘력과 지휘 범위의 강화 단계를 기억하고, 다음 단계 가격과 지휘 한 번의 효과를 계산한다.
public class CommandLevels
{
    public const int StartingPowerLevel = 0;
    public const int StartingRangeLevel = 1;
    public const int MaxLevel = 3;

    private const int PercentRange = 100;
    private const decimal PowerStepSeconds = 0.1m;

    private readonly RunRules _rules;

    public int PowerLevel { get; private set; }
    public int RangeLevel { get; private set; }

    // 지휘력 1단계마다 한 번의 지휘가 개미를 앞으로 보내는 시간이 늘어난다.
    public decimal BonusSeconds => PowerLevel * PowerStepSeconds;

    // 저장에서 읽은 단계가 범위 밖이면 InvalidDataException을 던진다.
    public CommandLevels(RunRules rules, int powerLevel, int rangeLevel)
    {
        _rules = rules;
        PowerLevel = ValidateLevel(powerLevel, StartingPowerLevel);
        RangeLevel = ValidateLevel(rangeLevel, StartingRangeLevel);
    }

    public int GetLevel(CommandUpgrade upgrade) => upgrade switch
    {
        CommandUpgrade.Power => PowerLevel,
        CommandUpgrade.Range => RangeLevel,
        _ => throw new ArgumentOutOfRangeException(nameof(upgrade), upgrade, "지휘 강화 종류가 아닙니다."),
    };

    // 상한에 닿은 강화는 다음 가격이 없다. 가격은 사는 단계의 조각 단가를 기준으로 한다.
    public bool TryGetCost(CommandUpgrade upgrade, int stageIndex, out Money cost)
    {
        int nextLevel = GetLevel(upgrade) + 1;
        cost = default;

        if (nextLevel > MaxLevel)
        {
            return false;
        }

        cost = _rules.CalculateUpgradeCost(stageIndex, nextLevel);

        return true;
    }

    // 돈을 받는 쪽인 Organization만 부른다.
    internal void Raise(CommandUpgrade upgrade)
    {
        switch (upgrade)
        {
            case CommandUpgrade.Power:
                PowerLevel++;
                break;
            case CommandUpgrade.Range:
                RangeLevel++;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(upgrade), upgrade, "지휘 강화 종류가 아닙니다.");
        }
    }

    // 범위 L, 이동 조 수 N일 때 한 번의 지휘가 닿는 조 수는 1 + L + 내림(N × L ÷ 100)이다.
    public int CalculateTargetCount(int movingSquadCount)
    {
        return 1 + RangeLevel + (movingSquadCount * RangeLevel / PercentRange);
    }

    private static int ValidateLevel(int level, int startingLevel)
    {
        if (level < startingLevel || level > MaxLevel)
        {
            throw new InvalidDataException($"저장된 지휘 강화 단계가 범위 밖입니다: {level}");
        }

        return level;
    }
}
