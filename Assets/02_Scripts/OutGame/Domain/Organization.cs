using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// 한 판의 돈과 조를 규칙대로 바꾸는 유일한 창구다. 카드 추첨과 고른 카드는 CardDeck에 맡긴다.
public class Organization
{
    private const int PercentRange = 100;
    private const int UpgradeUnlockStageIndex = 1;
    private const int RequiredAssistedDeliveries = 3;
    private const int MergeUnlockStageIndex = 2;
    private const decimal MergeGrowthSeconds = 30m;
    private const decimal GoldenLoadMultiplier = 2m;

    private readonly RunRules _rules;
    private readonly Random _random;
    private readonly Dictionary<int, Squad> _squadsById = new();
    private readonly HashSet<int> _settledCargoIds = new();
    private readonly HashSet<int> _assistedCargoIds = new();
    private readonly List<MergePair> _pendingMerges = new();
    private readonly HashSet<int> _reservedSquadIds = new();
    private readonly CardDeck _cards;
    private int _lastSquadId;
    private int _stageIndex;

    // 괴력 카드 효과를 넣기 전의 근력 합계다.
    private decimal _baseStrength;

    // 합성으로 조가 줄어도 영입가는 내려가지 않으므로 조 개수와 따로 센다.
    private int _hireCount;

    public Money Balance { get; private set; }
    public Money Revenue { get; private set; }
    public SegmentReward Segments { get; } = new();
    public decimal TotalStrength => (_baseStrength * (1m + GetCardRate(CardAbility.Might))) + Segments.StrengthBonus;
    public bool IsRallied { get; private set; }
    public bool IsBodySold { get; private set; }

    // 마지막 단계의 본체를 팔면 판이 끝난다. 다음 단계가 없으므로 판매 상태가 다시 풀리지 않는다.
    public bool IsCleared => IsBodySold && IsFinalStage;
    public int PeakSquadCount { get; private set; }
    public int MaturityCount { get; private set; }
    public int AssistedDeliveryCount { get; private set; }
    public int StageIndex => _stageIndex;
    public bool IsFinalStage => _stageIndex == _rules.StageCount - 1;
    public int SquadCount => _squadsById.Count;
    public Money HireCost => _rules.CalculateHireCost(_stageIndex, _hireCount);
    public decimal RequiredStrength => _rules.GetRequiredStrength(_stageIndex);
    public bool CanRally => !IsRallied && TotalStrength >= RequiredStrength;
    public bool CanHoldCommand => AssistedDeliveryCount >= RequiredAssistedDeliveries;
    public bool IsMergeUnlocked => _stageIndex >= MergeUnlockStageIndex;
    public bool IsGrowthPaused { get; private set; }
    public bool CanMerge => TryFindMergeCandidate(out _);
    public bool IsUpgradeUnlocked => _stageIndex >= UpgradeUnlockStageIndex;

    // 단계를 올리는 일은 돈을 받는 Upgrade만 한다. 바깥은 단계와 효과를 읽기만 한다.
    public CommandLevels CommandLevels { get; }

    // 단계가 넘어간 직후 고를 수 있는 카드다. 고르거나 고를 카드가 없으면 비어 있다.
    public IReadOnlyList<Card> PendingCards => _cards.PendingCards;

    public Organization(RunRules rules, Random random)
    {
        _rules = rules;
        _random = random;
        _cards = new CardDeck(random, Array.Empty<Card>());
        CommandLevels = new CommandLevels(rules, CommandLevels.StartingPowerLevel, CommandLevels.StartingRangeLevel);

        RegisterHire(AntKind.Carrier, AntGrade.Common);
    }

    // 저장된 진행 상태에서 판을 이어 간다. 처음 한 조를 새로 등록하지 않는다.
    public Organization(RunRules rules, Random random, ProgressSnapshot snapshot)
    {
        _rules = rules;
        _random = random;

        if (snapshot.StageIndex < 0 || snapshot.StageIndex >= rules.StageCount)
        {
            throw new InvalidDataException($"저장된 단계 번호가 기획표에 없습니다: {snapshot.StageIndex}");
        }

        _stageIndex = snapshot.StageIndex;
        Balance = snapshot.Balance;
        Revenue = snapshot.Revenue;
        _hireCount = snapshot.HireCount;
        Segments = snapshot.Segments.Copy();

        foreach (Squad squad in snapshot.Squads)
        {
            // 성숙 시계는 저장하지 않으므로 복원한 조는 항상 성숙 상태로 연다.
            var restored = new Squad(squad.Id, squad.Kind, squad.Grade);
            _squadsById.Add(restored.Id, restored);
            _lastSquadId = Math.Max(_lastSquadId, restored.Id);
            _baseStrength += _rules.CalculateStrength(restored);
        }

        _cards = new CardDeck(random, snapshot.Cards);
        CommandLevels = new CommandLevels(rules, snapshot.CommandPowerLevel, snapshot.CommandRangeLevel);
        PeakSquadCount = Math.Max(snapshot.PeakSquadCount, _squadsById.Count);
        MaturityCount = snapshot.MaturityCount;

        // 끝난 판을 판매 전으로 열면 마지막 본체를 다시 팔아 판매액을 두 번 받는다.
        if (snapshot.IsCleared && !IsFinalStage)
        {
            throw new InvalidDataException("마지막 단계가 아닌데 끝난 판으로 저장돼 있습니다.");
        }

        IsRallied = snapshot.IsCleared;
        IsBodySold = snapshot.IsCleared;
    }

    public Squad GetSquad(int squadId) => _squadsById[squadId];

    public ProgressSnapshot CreateSnapshot()
    {
        return new ProgressSnapshot(
            Balance,
            Revenue,
            _hireCount,
            _squadsById.Values.ToList(),
            _stageIndex,
            _cards.CreatePickedCards(),
            CommandLevels.PowerLevel,
            CommandLevels.RangeLevel,
            Segments.Copy(),
            PeakSquadCount,
            MaturityCount,
            IsCleared);
    }

    public bool TryGetUpgradeCost(CommandUpgrade upgrade, out Money cost) =>
        CommandLevels.TryGetCost(upgrade, _stageIndex, out cost);

    public CommandFailure Upgrade(CommandUpgrade upgrade)
    {
        if (!IsUpgradeUnlocked)
        {
            return CommandFailure.UpgradeLocked;
        }

        if (!TryGetUpgradeCost(upgrade, out Money cost))
        {
            return CommandFailure.UpgradeMaxed;
        }

        if (!Balance.CanAfford(cost))
        {
            return CommandFailure.InsufficientBalance;
        }

        Balance = Balance.Subtract(cost);
        CommandLevels.Raise(upgrade);

        return CommandFailure.None;
    }

    // 도착보다 먼저 불러야 같은 틱의 도착이 도움 납품으로 센다.
    public void MarkAssisted(int cargoId)
    {
        if (!_settledCargoIds.Contains(cargoId))
        {
            _assistedCargoIds.Add(cargoId);
        }
    }

    public CommandFailure SettleOnce(int cargoId, int squadId, out Delivery delivery)
    {
        delivery = default;

        if (_settledCargoIds.Contains(cargoId))
        {
            return CommandFailure.AlreadySettled;
        }

        // 없는 조면 여기서 예외가 난다. 짐을 정산됨으로 적기 전에 계산해야 상태가 어긋나지 않는다.
        Money amount = CalculateCardSaleAmount(_rules.CalculateSaleAmount(_stageIndex, _squadsById[squadId]));

        _settledCargoIds.Add(cargoId);
        Balance = Balance.Add(amount);
        Revenue = Revenue.Add(amount);
        delivery = new Delivery(amount, Balance);

        if (_assistedCargoIds.Remove(cargoId) && AssistedDeliveryCount < RequiredAssistedDeliveries)
        {
            AssistedDeliveryCount++;
        }

        return CommandFailure.None;
    }

    public CommandFailure Hire(AntKind kind, out Recruitment recruitment)
    {
        recruitment = default;

        if (IsRallied)
        {
            return CommandFailure.RallyInProgress;
        }

        Money cost = HireCost;

        if (!Balance.CanAfford(cost))
        {
            return CommandFailure.InsufficientBalance;
        }

        AntGrade grade = _rules.GetGrade(_random.Next(PercentRange));
        Balance = Balance.Subtract(cost);
        int squadId = RegisterHire(kind, grade);
        recruitment = new Recruitment(squadId, cost);

        return CommandFailure.None;
    }

    // 집결을 시작하면 되돌리지 않는다. 남은 짐 정산은 집결 뒤에도 같은 정산 창구를 쓴다.
    public CommandFailure Rally()
    {
        if (IsRallied)
        {
            return CommandFailure.AlreadyRallied;
        }

        if (TotalStrength < RequiredStrength)
        {
            return CommandFailure.InsufficientStrength;
        }

        IsRallied = true;
        _pendingMerges.Clear();
        _reservedSquadIds.Clear();

        return CommandFailure.None;
    }

    // 도착 알림이 두 번 와도 본체 판매액은 한 번만 지급한다. 집결하지 않은 본체는 팔 수 없다.
    public CommandFailure SellBodyOnce(out Delivery delivery)
    {
        delivery = default;

        if (!IsRallied)
        {
            return CommandFailure.NotRallied;
        }

        if (IsBodySold)
        {
            return CommandFailure.BodyAlreadySold;
        }

        Money amount = _rules.GetBodyPrice(_stageIndex);

        IsBodySold = true;
        Balance = Balance.Add(amount);
        Revenue = Revenue.Add(amount);
        delivery = new Delivery(amount, Balance);

        return CommandFailure.None;
    }

    // 본체를 판 뒤 다음 표적으로 넘어간다. 돈과 조는 그대로 두고 집결과 판매 상태만 새 단계에서 다시 시작한다.
    public CommandFailure AdvanceStage()
    {
        if (!IsBodySold)
        {
            return CommandFailure.BodyNotSold;
        }

        if (IsFinalStage)
        {
            return CommandFailure.FinalStage;
        }

        _stageIndex++;
        IsRallied = false;
        IsBodySold = false;
        Segments.Reset();
        _cards.Offer();

        return CommandFailure.None;
    }

    public CommandFailure PickCard(int index) => _cards.Pick(index);

    // 집결한 뒤에는 운영이 멈추므로 작전도 받지 않는다.
    public CommandFailure Operate(EarthOperation operation) =>
        IsRallied ? CommandFailure.RallyInProgress : Segments.Operate(_stageIndex, operation);

    public bool IsMergeReserved(int squadId) => _reservedSquadIds.Contains(squadId);

    public void SetGrowthPaused(bool isPaused) => IsGrowthPaused = isPaused;

    public bool TryFindMergeCandidate(out MergePair pair) => TryFindMergeCandidate(AntGrade.Legendary, out pair);

    // 결과 등급이 상한을 넘는 쌍은 후보로 고르지 않는다.
    public bool TryFindMergeCandidate(AntGrade maxResultGrade, out MergePair pair)
    {
        pair = default;

        if (!IsMergeUnlocked || IsRallied)
        {
            return false;
        }

        bool hasPair = false;

        // 사전은 지운 자리를 다시 써서 번호 순서로 돌지 않는다. 짝이 있는 조 가운데 번호가 가장 앞선 조를 고른다.
        foreach (Squad first in _squadsById.Values)
        {
            bool isEarlier = !hasPair || first.Id < pair.FirstSquadId;

            if (!isEarlier || first.Grade >= maxResultGrade || !CanMergeSquad(first))
            {
                continue;
            }

            Squad second = FindMergePartner(first);

            if (second != null)
            {
                pair = new MergePair(first.Id, second.Id, first.Kind, first.Grade);
                hasPair = true;
            }
        }

        return hasPair;
    }

    public CommandFailure ReserveMerge(MergePair pair)
    {
        if (!IsMergeUnlocked)
        {
            return CommandFailure.MergeLocked;
        }

        if (IsRallied)
        {
            return CommandFailure.RallyInProgress;
        }

        if (pair.FirstSquadId == pair.SecondSquadId
            || !_squadsById.TryGetValue(pair.FirstSquadId, out Squad first)
            || !_squadsById.TryGetValue(pair.SecondSquadId, out Squad second))
        {
            return CommandFailure.InvalidMergePair;
        }

        if (_reservedSquadIds.Contains(first.Id) || _reservedSquadIds.Contains(second.Id))
        {
            return CommandFailure.MergeAlreadyReserved;
        }

        bool isValidPair = first.Kind == second.Kind && first.Grade == second.Grade
            && first.Grade < AntGrade.Legendary && first.IsMature && second.IsMature;

        if (!isValidPair)
        {
            return CommandFailure.InvalidMergePair;
        }

        _reservedSquadIds.Add(first.Id);
        _reservedSquadIds.Add(second.Id);
        _pendingMerges.Add(new MergePair(first.Id, second.Id, first.Kind, first.Grade));

        return CommandFailure.None;
    }

    // 두 조가 굴에 모이면 한 단계 높은 미성숙 조 하나로 바꾼다. 지급은 0이고 영입 횟수는 그대로다.
    public CommandFailure CompleteMerge(int firstSquadId, int secondSquadId, out int mergedSquadId)
    {
        mergedSquadId = 0;

        if (IsRallied)
        {
            return CommandFailure.RallyInProgress;
        }

        int reservationIndex = FindPendingMergeIndex(firstSquadId, secondSquadId);

        if (reservationIndex < 0)
        {
            return CommandFailure.MergeNotReserved;
        }

        MergePair reserved = _pendingMerges[reservationIndex];
        Squad first = _squadsById[reserved.FirstSquadId];
        Squad second = _squadsById[reserved.SecondSquadId];

        _pendingMerges.RemoveAt(reservationIndex);
        _reservedSquadIds.Remove(reserved.FirstSquadId);
        _reservedSquadIds.Remove(reserved.SecondSquadId);
        _squadsById.Remove(reserved.FirstSquadId);
        _squadsById.Remove(reserved.SecondSquadId);

        _lastSquadId++;
        var merged = new Squad(_lastSquadId, reserved.Kind, reserved.ResultGrade, MergeGrowthSeconds);
        _squadsById.Add(_lastSquadId, merged);
        _baseStrength += _rules.CalculateStrength(merged)
            - _rules.CalculateStrength(first)
            - _rules.CalculateStrength(second);
        mergedSquadId = _lastSquadId;

        return CommandFailure.None;
    }

    // 집결이나 카드 선택 중에는 성숙 시계가 멈춘다. 이번에 성숙한 조가 있으면 참을 돌려준다.
    public bool AdvanceGrowth(decimal seconds)
    {
        if (IsRallied || IsGrowthPaused || seconds <= 0m)
        {
            return false;
        }

        bool hasMatured = false;

        foreach (Squad squad in _squadsById.Values)
        {
            if (squad.IsMature)
            {
                continue;
            }

            decimal strengthBefore = _rules.CalculateStrength(squad);

            if (squad.AdvanceGrowth(seconds))
            {
                _baseStrength += _rules.CalculateStrength(squad) - strengthBefore;
                MaturityCount++;
                hasMatured = true;
            }
        }

        return hasMatured;
    }

    // 단체 계약은 조각 값을 올리고 황금 짐은 확률로 2배로 만든다. 구간 수익 효과는 카드 뒤에 곱한다. 본체 판매액에는 쓰지 않는다.
    private Money CalculateCardSaleAmount(Money amount)
    {
        decimal multiplier = 1m + GetCardRate(CardAbility.BulkContract);
        decimal goldenLoadChance = GetCardRate(CardAbility.GoldenLoad);

        if (goldenLoadChance > 0m && _random.Next(PercentRange) < goldenLoadChance * PercentRange)
        {
            multiplier *= GoldenLoadMultiplier;
        }

        return new Money(amount.Amount * multiplier * Segments.SaleMultiplier);
    }

    private decimal GetCardRate(CardAbility ability) => _cards.GetRate(ability);

    private int RegisterHire(AntKind kind, AntGrade grade)
    {
        _lastSquadId++;
        _hireCount++;
        var squad = new Squad(_lastSquadId, kind, grade);
        _squadsById.Add(_lastSquadId, squad);
        _baseStrength += _rules.CalculateStrength(squad);
        PeakSquadCount = Math.Max(PeakSquadCount, _squadsById.Count);

        return _lastSquadId;
    }

    private bool CanMergeSquad(Squad squad)
    {
        return squad.IsMature && squad.Grade < AntGrade.Legendary && !_reservedSquadIds.Contains(squad.Id);
    }

    private Squad FindMergePartner(Squad first)
    {
        Squad partner = null;

        foreach (Squad candidate in _squadsById.Values)
        {
            bool isEarlier = partner == null || candidate.Id < partner.Id;

            if (isEarlier && candidate.Id != first.Id && candidate.Kind == first.Kind
                && candidate.Grade == first.Grade && CanMergeSquad(candidate))
            {
                partner = candidate;
            }
        }

        return partner;
    }

    private int FindPendingMergeIndex(int firstSquadId, int secondSquadId)
    {
        for (int i = 0; i < _pendingMerges.Count; i++)
        {
            if (_pendingMerges[i].Matches(firstSquadId, secondSquadId))
            {
                return i;
            }
        }

        return -1;
    }
}
