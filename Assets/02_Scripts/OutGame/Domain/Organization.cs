using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// 한 판의 돈과 조를 규칙대로 바꾸는 유일한 창구다.
public class Organization
{
    private const int PercentRange = 100;
    private const int RequiredAssistedDeliveries = 3;

    private readonly RunRules _rules;
    private readonly Random _random;
    private readonly Dictionary<int, Squad> _squadsById = new();
    private readonly HashSet<int> _settledCargoIds = new();
    private readonly HashSet<int> _assistedCargoIds = new();
    private int _lastSquadId;
    private int _stageIndex;

    // 합성으로 조가 줄어도 영입가는 내려가지 않으므로 조 개수와 따로 센다.
    private int _hireCount;

    public Money Balance { get; private set; }
    public Money Revenue { get; private set; }
    public decimal TotalStrength { get; private set; }
    public bool IsRallied { get; private set; }
    public bool IsBodySold { get; private set; }
    public int AssistedDeliveryCount { get; private set; }
    public int StageIndex => _stageIndex;
    public bool IsFinalStage => _stageIndex == _rules.StageCount - 1;
    public int SquadCount => _squadsById.Count;
    public Money HireCost => _rules.CalculateHireCost(_stageIndex, _hireCount);
    public decimal RequiredStrength => _rules.GetRequiredStrength(_stageIndex);
    public bool CanRally => !IsRallied && TotalStrength >= RequiredStrength;
    public bool CanHoldCommand => AssistedDeliveryCount >= RequiredAssistedDeliveries;

    public Organization(RunRules rules, Random random)
    {
        _rules = rules;
        _random = random;
        _stageIndex = 0;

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

        foreach (Squad squad in snapshot.Squads)
        {
            _squadsById.Add(squad.Id, squad);
            _lastSquadId = Math.Max(_lastSquadId, squad.Id);
            TotalStrength += _rules.CalculateStrength(squad);
        }
    }

    public Squad GetSquad(int squadId) => _squadsById[squadId];

    public ProgressSnapshot CreateSnapshot()
    {
        return new ProgressSnapshot(Balance, Revenue, _hireCount, _squadsById.Values.ToList(), _stageIndex);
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
        Money amount = _rules.CalculateSaleAmount(_stageIndex, _squadsById[squadId]);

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

        return CommandFailure.None;
    }

    private int RegisterHire(AntKind kind, AntGrade grade)
    {
        _lastSquadId++;
        _hireCount++;
        var squad = new Squad(_lastSquadId, kind, grade);
        _squadsById.Add(_lastSquadId, squad);
        TotalStrength += _rules.CalculateStrength(squad);

        return _lastSquadId;
    }
}
