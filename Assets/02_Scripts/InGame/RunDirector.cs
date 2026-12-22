using System;
using System.Collections.Generic;
using UnityEngine;

// 지휘 파동과 도착을 정해진 순서로 처리해 개미의 왕복을 돈으로 바꾸고, 집결이면 개미를 본체로 모은다.
public class RunDirector : MonoBehaviour
{
    private const float AssistSeconds = 0.35f;

    // 본체를 팔면 다음 단계로 넘어가므로, 지급 직후 게임이 이 시간만큼 멈춘다(사령관 결정 2026-12-21).
    // 아트 바이블 「판매 강조 0.5초에 정적 0.15초 포함」의 정적이다. 멈춘 동안은 실제 시간으로 잰다.
    private const float FreezeDurationSeconds = 0.15f;

    // 영입한 개미는 표적 바로 옆에 내려 곧 조각을 집는다.
    private const float HiredStartProgress = 0.9f;

    [SerializeField] private CargoCarrier _antPrefab;
    [SerializeField] private Transform _market;
    [SerializeField] private Transform _target;
    [SerializeField] private Camera _camera;
    [SerializeField] private float _gatherRadius = 1.5f; // 본체 중심에서 첫 고리까지의 거리

    private readonly MergeQueue _mergeQueue = new();
    private readonly List<MergePair> _readyMerges = new();
    private readonly TimeScalePause _freezePause = new();
    private readonly TimeScalePause _zoomPause = new();
    private readonly TimeScalePause _cardPause = new();
    private CarrierRoster _roster;
    private CommandWaves _commandWaves;
    private Organization _organization;
    private int _lastCargoId;

    public event Action RunBegan;
    public event Action BalanceChanged;
    public event Action RallyStarted;
    public event Action StageChanged;
    public event Action SquadsChanged;
    public event Action MergeCompleted;
    public event Action CardOfferChanged;
    public event Action SegmentLifted;
    public event Action RunFinished;
    public event Action<CargoCarrier> CargoLoaded;
    public event Action<CargoCarrier> CargoAssisted;
    public event Action<CargoCarrier> SquadCommanded;

    public bool IsRunning => _organization != null;
    public Money Balance => _organization.Balance;
    public Money Revenue => _organization.Revenue;
    public Money HireCost => _organization.HireCost;
    public decimal TotalStrength => _organization.TotalStrength;
    public decimal RequiredStrength => _organization.RequiredStrength;
    public bool CanRally => _organization.CanRally;
    public bool CanMerge => _organization.CanMerge;
    public bool IsUpgradeUnlocked => _organization.IsUpgradeUnlocked;
    public bool IsRallied => _organization.IsRallied;
    public int StageIndex => _organization.StageIndex;
    public AutoMerge AutoMerge { get; } = new();
    public AutoHire AutoHire { get; } = new();
    public SegmentReward Segments => _organization.Segments;

    // 본체 판매 지급 직후 게임이 멈춰 있는 동안 참이다.
    public bool IsFrozen => _freezePause.IsPaused;

    // 줌아웃이 진행되는 동안 참이다. 이 동안 시계와 입력이 멈춰 있다.
    public bool IsZooming => _zoomPause.IsPaused;

    // 고를 카드가 떠 있는 동안 참이다. 이 동안 게임은 멈춰 있다.
    public bool IsChoosingCard => IsRunning && _organization.PendingCards.Count > 0;

    public IReadOnlyList<Card> PendingCards => _organization.PendingCards;

    private void Awake()
    {
        _roster = new CarrierRoster(_antPrefab, transform);
        _commandWaves = new CommandWaves(new AssistTargetFinder(_camera, _roster.Carriers, _mergeQueue), _market);
    }

    private void OnDisable()
    {
        if (IsFrozen)
        {
            _freezePause.Resume();
        }
        else if (IsZooming)
        {
            _zoomPause.Resume();
        }
        else if (IsChoosingCard)
        {
            _cardPause.Resume();
            SetGrowthPaused(false);
        }
    }

    // 서버 기획표를 받은 뒤에야 판이 시작된다. 집결한 뒤에는 모이는 이동만 한다.
    private void Update()
    {
        if (!IsRunning)
        {
            return;
        }

        if (_freezePause.HasEnded)
        {
            _freezePause.Resume();
            AdvanceStage();
        }

        if (_zoomPause.HasEnded)
        {
            _zoomPause.Resume();
        }

        // 카드를 고르기 전과 줌이 끝나기 전, 판이 끝난 뒤에는 클릭 지원도 개미 이동도 하지 않는다.
        if (IsChoosingCard || IsZooming || _organization.IsCleared)
        {
            return;
        }

        if (_organization.IsRallied)
        {
            Gather(Time.deltaTime);
            return;
        }

        if (_organization.AdvanceGrowth((decimal)Time.deltaTime))
        {
            SquadsChanged?.Invoke();
        }

        bool wasStarted = Segments.IsStarted;

        if (Segments.Apply(StageIndex, TotalStrength, RequiredStrength) > 0)
        {
            SegmentLifted?.Invoke();
            BalanceChanged?.Invoke();
        }
        else if (Segments.IsStarted != wasStarted)
        {
            BalanceChanged?.Invoke();
        }

        if (AutoMerge.TryAdvance(_organization, (decimal)Time.deltaTime, out MergePair autoPair))
        {
            ReserveMerge(autoPair);
        }

        if (AutoHire.TryAdvance(_organization, (decimal)Time.deltaTime, out Recruitment autoRecruitment))
        {
            SpawnHired(autoRecruitment);
        }

        // 지휘를 도착보다 먼저 반영한다.
        SendWaves();
        FlushReadyMerges();

        // 목록이 인터페이스라 foreach는 매 프레임 열거자를 할당하므로 번호로 돈다.
        for (int i = 0; i < _roster.Carriers.Count; i++)
        {
            Advance(_roster.Carriers[i], Time.deltaTime);
        }

        FlushReadyMerges();
    }

    public ProgressSnapshot CreateSnapshot() => _organization.CreateSnapshot();

    // 저장된 진행이 있으면 그 상태에서 이어 가고, 없으면 새 판을 시작한다.
    public void Begin(GameConfig config, ProgressSnapshot snapshot)
    {
        RunRules rules = config.CreateRunRules();
        _organization = snapshot == null
            ? new Organization(rules, new System.Random())
            : new Organization(rules, new System.Random(), snapshot);

        foreach (Squad squad in _organization.CreateSnapshot().Squads)
        {
            SpawnAnt(squad.Id, 0f);
        }

        BalanceChanged?.Invoke();
        RunBegan?.Invoke();

        // 서버가 기록을 확정하기 전에 꺼진 판이면 들어오자마자 다시 확정한다. 지구 본체를 다시 팔지 않는다.
        if (_organization.IsCleared)
        {
            RunFinished?.Invoke();
        }
    }

    // 줌이 도는 동안 운반과 성숙 시계를 멈춘다. 카드 정지와 같은 timeScale 방식이라 멈춘 동안은 실제 시간으로 잰다.
    public void PauseForZoom(float seconds)
    {
        if (IsZooming)
        {
            return;
        }

        _zoomPause.Pause(seconds);
    }

    public void Hire()
    {
        if (IsChoosingCard || IsZooming
            || _organization.Hire(AntKind.Carrier, out Recruitment recruitment) != CommandFailure.None)
        {
            return;
        }

        SpawnHired(recruitment);
    }

    public int GetUpgradeLevel(CommandUpgrade upgrade) => _organization.CommandLevels.GetLevel(upgrade);

    public bool TryGetUpgradeCost(CommandUpgrade upgrade, out Money cost) =>
        _organization.TryGetUpgradeCost(upgrade, out cost);

    // 영입과 같이 카드 선택과 줌 동안에는 받지 않는다. 잔액 변경으로 화면과 저장이 함께 갱신된다.
    public void Upgrade(CommandUpgrade upgrade)
    {
        if (IsChoosingCard || IsZooming || _organization.Upgrade(upgrade) != CommandFailure.None)
        {
            return;
        }

        BalanceChanged?.Invoke();
    }

    // 돈은 그대로지만 다음 영입 종류와 다음 효과와 저장할 진행이 바뀌므로 잔액 변경과 같은 갱신 경로를 쓴다.
    public void SetPolicy(HirePolicy policy)
    {
        if (policy == Segments.Policy)
        {
            return;
        }

        Segments.SetPolicy(policy);
        AutoHire.RestartRatio();
        BalanceChanged?.Invoke();
    }

    // 고르는 동안에도 운반은 이어진다. 근력과 판매 배율과 저장할 진행이 바뀌므로 잔액 변경과 같은 갱신 경로를 쓴다.
    public void Operate(EarthOperation operation)
    {
        if (IsChoosingCard || IsZooming || _organization.Operate(operation) != CommandFailure.None)
        {
            return;
        }

        BalanceChanged?.Invoke();
    }

    // 집결이 받아들여진 순간 남은 짐을 정산하고, 모든 개미가 본체로 향하게 한다.
    public void Rally()
    {
        if (IsChoosingCard || IsZooming || _organization.Rally() != CommandFailure.None)
        {
            return;
        }

        _commandWaves.Reset();
        _mergeQueue.Clear();
        _readyMerges.Clear();

        for (int i = 0; i < _roster.Carriers.Count; i++)
        {
            SettleCargo(_roster.Carriers[i]);
            _roster.Carriers[i].Motor.BeginGather(GatherRing.CalculateSlot(
                _target.position, _gatherRadius * _target.localScale.x, i));
        }

        RallyStarted?.Invoke();
    }

    public void RestartGather()
    {
        for (int i = 0; i < _roster.Carriers.Count; i++)
        {
            _roster.Carriers[i].Motor.RestartGather();
        }
    }

    // 지급이 실제로 일어난 때만 멈추므로 도착 알림이 겹쳐도 멈춤이 다시 늘어나지 않는다.
    public void SellBody()
    {
        if (_organization.SellBodyOnce(out _) != CommandFailure.None)
        {
            return;
        }

        _freezePause.Pause(FreezeDurationSeconds);
        BalanceChanged?.Invoke();
    }

    public bool TryFindMergeCandidate(out MergePair pair) => _organization.TryFindMergeCandidate(out pair);

    // 영입·집결과 같이 카드 선택과 줌 동안에는 받지 않는다.
    public CommandFailure ReserveMerge(MergePair pair)
    {
        if (IsChoosingCard || IsZooming)
        {
            return CommandFailure.MergeLocked;
        }

        CommandFailure failure = _organization.ReserveMerge(pair);

        if (failure != CommandFailure.None)
        {
            return failure;
        }

        _mergeQueue.Enqueue(pair);
        SquadsChanged?.Invoke();

        return CommandFailure.None;
    }

    public void SetGrowthPaused(bool isPaused) => _organization.SetGrowthPaused(isPaused);

    // 연타해도 도메인이 둘째부터 거절하므로 카드 효과는 한 번만 반영된다.
    public void PickCard(int index)
    {
        if (_organization.PickCard(index) != CommandFailure.None)
        {
            return;
        }

        _cardPause.Resume();
        SetGrowthPaused(false);
        CardOfferChanged?.Invoke();
        StageChanged?.Invoke();
        // 새 단계는 고른 뒤에야 알린다. 근력과 저장할 진행도 바뀌므로 잔액 변경과 같은 갱신 경로를 쓴다.
        BalanceChanged?.Invoke();
    }

    // 멈춤이 끝난 뒤에만 부른다. 마지막 단계에서는 도메인이 거절하고, 판매 뒤의 멈춤은 한 번뿐이라 판 끝도 한 번만 알린다.
    private void AdvanceStage()
    {
        if (_organization.AdvanceStage() != CommandFailure.None)
        {
            if (_organization.IsCleared)
            {
                RunFinished?.Invoke();
            }

            return;
        }

        for (int i = 0; i < _roster.Carriers.Count; i++)
        {
            _roster.Carriers[i].Motor.ResetToStart();
        }

        if (IsChoosingCard)
        {
            _cardPause.Pause(float.PositiveInfinity);
            SetGrowthPaused(true);
            CardOfferChanged?.Invoke();
            return;
        }

        StageChanged?.Invoke();
    }

    private void SpawnAnt(int squadId, float progress)
    {
        CargoCarrier carrier = _roster.Spawn(_organization.GetSquad(squadId), out float laneOffset);
        carrier.Motor.Initialize(_market.position, _target.position, laneOffset, progress);
    }

    // 영입 투하가 일어나면 길게 누르기를 끊는다. 자동 영입도 같다.
    private void SpawnHired(Recruitment recruitment)
    {
        _commandWaves.StopHolding();
        SpawnAnt(recruitment.SquadId, HiredStartProgress);
        BalanceChanged?.Invoke();
    }

    private void SendWaves()
    {
        int waveCount = _commandWaves.ReadWaveCount(_organization, Time.deltaTime);

        for (int i = 0; i < waveCount; i++)
        {
            SendWave();
        }
    }

    // 한 번의 지휘는 고른 개미마다 한 번씩만 적용된다.
    private void SendWave()
    {
        float seconds = AssistSeconds + (float)_organization.CommandLevels.BonusSeconds;

        foreach (CargoCarrier carrier in _commandWaves.PickTargets(_organization))
        {
            SquadCommanded?.Invoke(carrier);

            if (_commandWaves.IsDirect && carrier.IsCarrying)
            {
                _organization.MarkAssisted(carrier.CargoId);
                CargoAssisted?.Invoke(carrier);
            }

            Advance(carrier, seconds);
        }
    }

    // 클릭과 시간 진행이 같은 도착 처리를 지나 정산이 한 번만 일어난다.
    private void Advance(CargoCarrier carrier, float seconds)
    {
        if (_mergeQueue.IsWaitingAtBurrow(carrier.SquadId) || !carrier.Motor.Advance(seconds))
        {
            return;
        }

        // 도착해서 귀환으로 바뀌었으면 표적에 닿은 것이다.
        if (carrier.Motor.IsReturning)
        {
            _lastCargoId++;
            carrier.Load(_lastCargoId);
            CargoLoaded?.Invoke(carrier);
            return;
        }

        SettleCargo(carrier);
        HandleBurrowArrival(carrier);
    }

    private void HandleBurrowArrival(CargoCarrier carrier)
    {
        if (!_organization.IsMergeReserved(carrier.SquadId))
        {
            return;
        }

        carrier.Motor.ResetToStart();

        if (_mergeQueue.TryArriveAtBurrow(carrier.SquadId, out MergePair readyPair))
        {
            _readyMerges.Add(readyPair);
        }
    }

    private void FlushReadyMerges()
    {
        if (_readyMerges.Count == 0)
        {
            return;
        }

        for (int i = 0; i < _readyMerges.Count; i++)
        {
            CompleteMerge(_readyMerges[i]);
        }

        _readyMerges.Clear();
    }

    private void CompleteMerge(MergePair pair)
    {
        _mergeQueue.ClearWaiting(pair);

        if (_organization.CompleteMerge(pair.FirstSquadId, pair.SecondSquadId, out int mergedSquadId)
            != CommandFailure.None)
        {
            return;
        }

        _roster.Remove(pair.FirstSquadId);
        _roster.Remove(pair.SecondSquadId);
        SpawnAnt(mergedSquadId, 0f);
        SquadsChanged?.Invoke();
        MergeCompleted?.Invoke();
    }

    // 짐 번호로 한 번만 지급되므로 도착과 집결이 겹쳐도 같은 짐이 두 번 들어오지 않는다.
    private void SettleCargo(CargoCarrier carrier)
    {
        if (!carrier.IsCarrying)
        {
            return;
        }

        CommandFailure failure = _organization.SettleOnce(carrier.CargoId, carrier.SquadId, out _);
        carrier.Unload();

        if (failure == CommandFailure.None)
        {
            BalanceChanged?.Invoke();
        }
    }

    private void Gather(float seconds)
    {
        for (int i = 0; i < _roster.Carriers.Count; i++)
        {
            _roster.Carriers[i].Motor.Gather(seconds);
        }
    }
}
