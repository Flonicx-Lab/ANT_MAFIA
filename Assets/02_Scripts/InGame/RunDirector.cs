using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 클릭 지원과 도착을 정해진 순서로 처리해 개미의 왕복을 돈으로 바꾸고, 집결이면 개미를 본체로 모은다.
public class RunDirector : MonoBehaviour
{
    private const float AssistSeconds = 0.35f;
    private const float HoldIntervalSeconds = 0.5f;
    private const float SelectionRadiusPixels = 18f;

    // 본체를 팔면 다음 단계로 넘어가므로, 지급 직후 게임이 이 시간만큼 멈춘다(사령관 결정 2026-12-21).
    // 아트 바이블 「판매 강조 0.5초에 정적 0.15초 포함」의 정적이다. 멈춘 동안은 실제 시간으로 잰다.
    private const float FreezeDurationSeconds = 0.15f;

    // 영입한 개미는 표적 바로 옆에 내려 곧 조각을 집는다.
    private const float HiredStartProgress = 0.9f;
    private const float LaneSpacing = 0.45f;
    private const int LaneCount = 5;

    // 모일 자리는 본체를 둘러싼 고리다. 한 고리가 차면 바깥에 새 고리를 만든다.
    private const int SlotsPerRing = 8;
    private const float RingAngle = 2f * Mathf.PI / SlotsPerRing;
    private const float RingSpacing = 0.6f;

    [SerializeField] private CargoCarrier _antPrefab;
    [SerializeField] private Transform _market;
    [SerializeField] private Transform _target;
    [SerializeField] private Camera _camera;
    [SerializeField] private float _gatherRadius = 1.5f; // 본체 중심에서 첫 고리까지의 거리

    private readonly List<CargoCarrier> _carriers = new();
    private readonly HoldCommand _holdCommand = new(HoldIntervalSeconds);
    private readonly MergeQueue _mergeQueue = new();
    private readonly List<MergePair> _readyMerges = new();
    private Organization _organization;
    private int _lastCargoId;
    private bool _isHolding;
    private float _freezeEndRealTime;
    private float _timeScaleBeforeFreeze = 1f;

    public event Action BalanceChanged;
    public event Action RallyStarted;
    public event Action StageChanged;
    public event Action SquadsChanged;
    public event Action MergeCompleted;
    public event Action<CargoCarrier> CargoLoaded;
    public event Action<CargoCarrier> CargoAssisted;

    public bool IsRunning => _organization != null;
    public Money Balance => _organization.Balance;
    public Money HireCost => _organization.HireCost;
    public decimal TotalStrength => _organization.TotalStrength;
    public decimal RequiredStrength => _organization.RequiredStrength;
    public bool CanRally => _organization.CanRally;
    public bool CanMerge => _organization.CanMerge;
    public bool IsRallied => _organization.IsRallied;
    public int StageIndex => _organization.StageIndex;

    // 본체 판매 지급 직후 게임이 멈춰 있는 동안 참이다.
    public bool IsFrozen { get; private set; }

    private void OnDisable()
    {
        if (IsFrozen)
        {
            Unfreeze();
        }
    }

    // 서버 기획표를 받은 뒤에야 판이 시작된다. 집결한 뒤에는 모이는 이동만 한다.
    private void Update()
    {
        if (!IsRunning)
        {
            return;
        }

        if (IsFrozen && Time.unscaledTime >= _freezeEndRealTime)
        {
            Unfreeze();
            AdvanceStage();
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

        // 지원 클릭을 도착보다 먼저 반영한다.
        AssistOnPress();
        FlushReadyMerges();

        foreach (CargoCarrier carrier in _carriers)
        {
            Advance(carrier, Time.deltaTime);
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
    }

    public void Hire()
    {
        CommandFailure failure = _organization.Hire(AntKind.Carrier, out Recruitment recruitment);

        if (failure != CommandFailure.None)
        {
            return;
        }

        SpawnAnt(recruitment.SquadId, HiredStartProgress);
        BalanceChanged?.Invoke();
    }

    // 집결이 받아들여진 순간 남은 짐을 정산하고, 모든 개미가 본체로 향하게 한다.
    public void Rally()
    {
        if (_organization.Rally() != CommandFailure.None)
        {
            return;
        }

        _mergeQueue.Clear();
        _readyMerges.Clear();

        for (int i = 0; i < _carriers.Count; i++)
        {
            SettleCargo(_carriers[i]);
            _carriers[i].Motor.BeginGather(CalculateGatherSlot(i));
        }

        RallyStarted?.Invoke();
    }

    public void RestartGather()
    {
        foreach (CargoCarrier carrier in _carriers)
        {
            carrier.Motor.RestartGather();
        }
    }

    // 지급이 실제로 일어난 때만 멈추므로 도착 알림이 겹쳐도 멈춤이 다시 늘어나지 않는다.
    public void SellBody()
    {
        if (_organization.SellBodyOnce(out _) != CommandFailure.None)
        {
            return;
        }

        Freeze();
        BalanceChanged?.Invoke();
    }

    public bool TryFindMergeCandidate(out MergePair pair) => _organization.TryFindMergeCandidate(out pair);

    public CommandFailure ReserveMerge(MergePair pair)
    {
        CommandFailure failure = _organization.ReserveMerge(pair);

        if (failure != CommandFailure.None)
        {
            return failure;
        }

        _mergeQueue.Enqueue(pair);
        SquadsChanged?.Invoke();

        return CommandFailure.None;
    }

    public void SetGrowthPaused(bool isPaused)
    {
        _organization.SetGrowthPaused(isPaused);
    }

    // 멈춤이 끝난 뒤에만 부른다. 마지막 단계에서는 도메인이 거절해 아무것도 바뀌지 않는다.
    private void AdvanceStage()
    {
        if (_organization.AdvanceStage() != CommandFailure.None)
        {
            return;
        }

        foreach (CargoCarrier carrier in _carriers)
        {
            carrier.Motor.ResetToStart();
        }

        StageChanged?.Invoke();
    }

    private void Freeze()
    {
        _timeScaleBeforeFreeze = Time.timeScale;
        Time.timeScale = 0f;
        _freezeEndRealTime = Time.unscaledTime + FreezeDurationSeconds;
        IsFrozen = true;
    }

    private void Unfreeze()
    {
        Time.timeScale = _timeScaleBeforeFreeze;
        IsFrozen = false;
    }

    private void SpawnAnt(int squadId, float progress)
    {
        // 가운데 줄부터 위아래로 번갈아 채워 개미가 겹쳐 보이지 않게 한다.
        int lane = _carriers.Count % LaneCount;
        float laneOffset = (lane + 1) / 2 * (lane % 2 == 0 ? -LaneSpacing : LaneSpacing);
        CargoCarrier carrier = Instantiate(_antPrefab, transform);
        carrier.Initialize(squadId);
        carrier.Motor.Initialize(_market.position, _target.position, laneOffset, progress);
        _carriers.Add(carrier);
    }

    // 처음 누른 순간 한 번 지원한다. 길게 누르기가 열린 뒤에는 누르는 동안 0.5초마다 다시 지원한다.
    private void AssistOnPress()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null)
        {
            _isHolding = false;
            return;
        }

        if (pointer.press.wasPressedThisFrame)
        {
            bool isOverUi = EventSystem.current.IsPointerOverGameObject();

            // UI 위에서 시작한 누르기는 지휘하지 않는다.
            _isHolding = !isOverUi && _organization.CanHoldCommand;
            _holdCommand.Reset();

            if (isOverUi)
            {
                return;
            }

            AssistAt(pointer.position.ReadValue());
            return;
        }

        if (!_isHolding || !pointer.press.isPressed)
        {
            _isHolding = false;
            return;
        }

        int commandCount = _holdCommand.Advance(Time.deltaTime);

        for (int i = 0; i < commandCount; i++)
        {
            AssistAt(pointer.position.ReadValue());
        }
    }

    private void AssistAt(Vector2 screenPosition)
    {
        CargoCarrier carrier = FindAssistTarget(screenPosition);

        if (carrier == null)
        {
            return;
        }

        if (carrier.IsCarrying)
        {
            _organization.MarkAssisted(carrier.CargoId);
            CargoAssisted?.Invoke(carrier);
        }

        Advance(carrier, AssistSeconds);
    }

    // 범위 안에서는 짐 든 개미를 먼저, 그다음 가까운 개미를 고른다.
    private CargoCarrier FindAssistTarget(Vector2 screenPosition)
    {
        Vector2 point = _camera.ScreenToWorldPoint(screenPosition);
        float screenRadius = SelectionRadiusPixels * 2f * _camera.orthographicSize / _camera.pixelHeight;
        CargoCarrier best = null;
        float bestDistance = float.MaxValue;

        foreach (CargoCarrier carrier in _carriers)
        {
            if (_mergeQueue.IsWaitingAtBurrow(carrier.SquadId))
            {
                continue;
            }

            float distance = Vector2.Distance(point, carrier.transform.position);
            bool isInRange = distance <= Mathf.Max(screenRadius, carrier.Motor.SelectionRadius);

            if (isInRange && IsBetterTarget(carrier, distance, best, bestDistance))
            {
                best = carrier;
                bestDistance = distance;
            }
        }

        return best;
    }

    private bool IsBetterTarget(CargoCarrier carrier, float distance, CargoCarrier best, float bestDistance)
    {
        if (best == null || carrier.IsCarrying == best.IsCarrying)
        {
            return distance < bestDistance;
        }

        return carrier.IsCarrying;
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

        RemoveCarrier(pair.FirstSquadId);
        RemoveCarrier(pair.SecondSquadId);
        SpawnAnt(mergedSquadId, 0f);
        SquadsChanged?.Invoke();
        MergeCompleted?.Invoke();
    }

    private void RemoveCarrier(int squadId)
    {
        for (int i = 0; i < _carriers.Count; i++)
        {
            if (_carriers[i].SquadId != squadId)
            {
                continue;
            }

            CargoCarrier carrier = _carriers[i];
            _carriers.RemoveAt(i);
            Destroy(carrier.gameObject);
            return;
        }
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

    private Vector3 CalculateGatherSlot(int index)
    {
        int ring = index / SlotsPerRing;
        float angle = (index % SlotsPerRing) * RingAngle;
        var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

        return _target.position + (direction * (_gatherRadius + (ring * RingSpacing)));
    }

    private void Gather(float seconds)
    {
        foreach (CargoCarrier carrier in _carriers)
        {
            carrier.Motor.Gather(seconds);
        }
    }
}
