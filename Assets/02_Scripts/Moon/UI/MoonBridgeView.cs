using System.Collections.Generic;
using UnityEngine;

// 달을 가지러 온 개미가 한 마리씩 이어 붙여 만드는 다리와, 달이 땅에 닿은 뒤 풀려나 배웅하는 줄을 맡는다.
public class MoonBridgeView : MonoBehaviour
{
    private const float SlotGap = 0.42f;
    private const float SlotStagger = 0.1f;
    private const float FillGapSeconds = 0.22f; // 한꺼번에 와도 한 마리씩 붙는 것이 보인다
    private const float RushGapSeconds = 0.02f;
    private const float FillReach = 0.2f;
    private const float WaitGap = 0.45f;
    private const int WaitPlaceCount = 6;
    private const float WaitRowGap = 0.18f;
    private const float FirstWaitGap = 0.6f;
    private const float QueueGap = 0.4f;
    private const float QueueDistance = 2.5f; // 밑동에 이만큼 다가온 개미부터 차례를 준다
    private const float SagDepth = 0.45f;
    private const float SagReach = 4f; // 달에서 이만큼 떨어진 곳까지 함께 눌린다
    private const float FirmFootLength = 2f; // 땅에 박힌 밑동은 눌리지 않는다
    private const float ReleaseGapSeconds = 0.07f;
    private const float PulledDistance = 0.3f; // 달이 이만큼 끌려 나오면 하늘에서 빠진 것이다
    private const float RunSpeed = 15f;
    private const float ReturnSeconds = 0.7f;
    private const float NearHoleRatio = 0.8f; // 구멍 앞에 모인 무리와 섞이지 않는다
    private const float NearFootRatio = 0.1f;
    private const float FarSideY = 2.3f;
    private const float NearSideY = -1.3f;

    [SerializeField] private BridgeAntView _antPrefab;
    [SerializeField] private Transform _hole;
    [SerializeField] private Vector2 _foot = new(14f, 5.6f); // 밤 언덕의 풀밭이다
    [SerializeField] private Vector2 _bend = new(19.5f, 11.8f); // 달과 같은 높이라야 달 밑이 평평하다

    private readonly List<BridgeAntView> _ants = new();
    private readonly List<Vector2> _path = new();
    private readonly List<AntPathPlanner> _queue = new(); // 다리 끝을 기다리는 차례다. 먼저 온 개미가 앞이다
    private readonly HashSet<AntPathPlanner> _waiting = new(); // 이번 프레임에도 기다리는 개미다
    private int _slotCount;
    private int _attachedCount; // 붙은 소리를 낸 개미 수다
    private int _cheeringCount;
    private float _gapSeconds;
    private Vector2 _load;
    private float _loadDistance;
    private float _loadWeight;
    private bool _isLifting;

    public BridgeCurve Curve { get; private set; }
    public bool IsComplete => _ants.Count >= _slotCount;

    // 박자를 놓쳐 달이 제자리로 돌아가면 다시 거짓이다.
    public bool IsMoonPulled => _isLifting && _loadDistance < Curve.LoadLength - PulledDistance;

    private float SlotLength => Curve.Length / _slotCount;
    private bool IsLoadOnGround => _isLifting && _loadDistance <= 0f;
    private float BuiltLength => _ants.Count * SlotLength;

    // 이어 연 판에서는 짓는 모습 없이 이미 이어져 있다.
    public void Begin(Vector2 top, bool isBuilt)
    {
        Curve = new BridgeCurve(_foot, _bend, top);
        _slotCount = Mathf.CeilToInt(Curve.Length / SlotGap);

        while (isBuilt && !IsComplete)
        {
            Fill(_foot, AntEvolution.None);
            _ants[^1].SettleAtOnce();
        }

        _attachedCount = _ants.Count;
    }

    // 다리 끝에 닿은 개미가 부른다. 붙었으면 참이다.
    public bool TryFill(Vector2 position, AntEvolution evolution)
    {
        if (IsComplete || _gapSeconds > 0f
            || Vector2.Distance(position, Curve.FindPoint(BuiltLength)) > FillReach)
        {
            return false;
        }

        Fill(position, evolution);
        _gapSeconds = FillGapSeconds;

        return true;
    }

    // 다리 끝을 향해 겹치지 않게 늘어선 자리다. 다리가 자라면 줄도 함께 나아간다.
    public Vector2 FindQueuePoint(AntPathPlanner ant, Vector2 from)
    {
        if (!Curve.IsOn(from) && Vector2.Distance(from, _foot) > QueueDistance)
        {
            return _foot;
        }

        if (_waiting.Add(ant) && !_queue.Contains(ant))
        {
            _queue.Add(ant);
        }

        float distance = BuiltLength - (_queue.IndexOf(ant) * QueueGap);

        return distance >= 0f ? Curve.FindPoint(distance) : _foot + new Vector2(distance, 0f);
    }

    // 한 마리를 이어 붙인 개미가 다음 한 마리를 데리러 내려올 자리다.
    public Vector2 FindReturnPoint(int lane)
    {
        float distance = FirstWaitGap + (lane % WaitPlaceCount * WaitGap);

        return _foot - new Vector2(distance, WaitRowGap * (1 + (lane % 3)));
    }

    // 달을 드는 동안 매 프레임 부른다. distance는 밑동부터 잰 거리이고 땅에서는 0보다 작다. weight는 0에서 1까지다.
    public void FollowLoad(Vector2 load, float distance, float weight)
    {
        _isLifting = true;
        _load = load;
        _loadDistance = distance;
        _loadWeight = weight;
    }

    // 달의 무게로 눌린 다리 위의 자리다.
    public Vector2 FindPoint(float distance) => Curve.FindPoint(distance) + (Vector2.down * CalculateSag(distance));

    public void Follow(float deltaSeconds)
    {
        _gapSeconds -= deltaSeconds;

        // 다 잇기 전에 들기 시작하면 달려온 무리가 남은 자리를 서둘러 채운다.
        if (_isLifting && !IsComplete && _gapSeconds <= 0f)
        {
            Fill(Curve.FindPoint(BuiltLength), AntEvolution.None);
            _gapSeconds = RushGapSeconds;
        }

        if (IsLoadOnGround)
        {
            ReleaseNext();
        }
        else if (_cheeringCount > 0)
        {
            RecallAll();
        }

        for (int i = 0; i < _ants.Count; i++)
        {
            _ants[i].Sag = CalculateSag((i + 0.5f) * SlotLength);
            _ants[i].Follow(deltaSeconds, _load.x, Curve.IsOn(_ants[i].Position));
        }

        AnnounceAttached();

        // 다른 일로 떠난 개미의 차례를 비운다.
        _queue.RemoveAll(ant => !_waiting.Contains(ant));
        _waiting.Clear();
    }

    // 이어 붙은 차례대로 소리를 내고, 마지막 개미가 붙으면 다리가 달에 닿은 것이다.
    private void AnnounceAttached()
    {
        while (_attachedCount < _ants.Count && _ants[_attachedCount].IsAttached)
        {
            _attachedCount++;
            SoundPlayer.Instance.PlayBridgeStep(_attachedCount / (float)_slotCount);

            if (_attachedCount == _slotCount)
            {
                SoundPlayer.Instance.Play(SoundCue.BridgeDone);
            }
        }
    }

    private float CalculateSag(float distance)
    {
        float near = 1f - Mathf.Clamp01(Mathf.Abs(distance - _loadDistance) / SagReach);

        return SagDepth * _loadWeight * Mathf.SmoothStep(0f, 1f, near) * Mathf.Clamp01(distance / FirmFootLength);
    }

    private void Fill(Vector2 from, AntEvolution evolution)
    {
        int index = _ants.Count;
        float distance = (index + 0.5f) * SlotLength;
        float stagger = index % 2 == 0 ? SlotStagger : -SlotStagger;
        float degrees = Curve.FindDegrees(distance);
        Vector2 side = Quaternion.Euler(0f, 0f, degrees) * Vector2.up;
        BridgeAntView ant = Instantiate(_antPrefab, transform);
        ant.Begin(from, evolution);
        ant.TakeSlot(Curve.FindPoint(distance) + (side * stagger), degrees, index);
        _ants.Add(ant);
    }

    // 달 쪽 끝에 있던 개미부터 풀려나 구멍에 가까운 자리로 먼저 달려간다.
    private void ReleaseNext()
    {
        if (_cheeringCount >= _ants.Count || _gapSeconds > 0f)
        {
            return;
        }

        BridgeAntView ant = _ants[_ants.Count - 1 - _cheeringCount];
        Vector2 goal = FindCheerPoint(_cheeringCount);
        PlanPath(ant.Position, goal);
        ant.RunToCheer(_path, RunSpeed);
        _cheeringCount++;
        _gapSeconds = ReleaseGapSeconds;
    }

    // 박자를 놓치면 다시 다리가 된다.
    private void RecallAll()
    {
        foreach (BridgeAntView ant in _ants)
        {
            if (ant.IsCheering)
            {
                PlanPath(ant.Position, ant.Slot);
                ant.RunToSlot(_path, ReturnSeconds);
            }
        }

        _cheeringCount = 0;
    }

    private void PlanPath(Vector2 from, Vector2 goal)
    {
        _path.Clear();
        Curve.AddRoute(_path, from, goal);
        _path.Add(goal);
    }

    private Vector2 FindCheerPoint(int order)
    {
        float ratio = Mathf.Lerp(NearHoleRatio, NearFootRatio, order / Mathf.Max(1f, _ants.Count - 1f));
        float side = order % 2 == 0 ? FarSideY : NearSideY;

        return Vector2.Lerp(_foot, _hole.position, ratio) + (Vector2.up * side);
    }
}
