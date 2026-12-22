using System.Collections.Generic;
using UnityEngine;

// 달을 가지러 온 개미가 한 마리씩 이어 붙여 만드는 다리와, 달이 땅에 닿은 뒤 풀려나 배웅하는 줄을 맡는다.
public class MoonBridgeView : MonoBehaviour
{
    private const float SlotGap = 0.42f;
    private const float SlotStagger = 0.1f;
    private const float FillGapSeconds = 0.25f; // 한꺼번에 와도 한 마리씩 붙는 것이 보인다
    private const float RushGapSeconds = 0.02f;
    private const float FillReach = 0.2f;
    private const float WaitGap = 0.45f;
    private const int WaitPlaceCount = 6;
    private const float WaitRowGap = 0.18f;
    private const float ReleaseGapSeconds = 0.07f;
    private const float RunSpeed = 15f;
    private const float ReturnSeconds = 0.7f;
    private const float NearHoleRatio = 0.8f; // 구멍 앞에 모인 무리와 섞이지 않는다
    private const float NearFootRatio = 0.1f;
    private const float FarSideY = 2.3f;
    private const float NearSideY = -1.3f;

    [SerializeField] private BridgeAntView _antPrefab;
    [SerializeField] private Transform _hole;
    [SerializeField] private Vector2 _foot = new(23.2f, 5.6f); // 밤 언덕의 풀밭이다
    [SerializeField] private Vector2 _bend = new(26.3f, 6.6f);

    private readonly List<BridgeAntView> _ants = new();
    private readonly List<Vector2> _path = new();
    private int _slotCount;
    private int _cheeringCount;
    private float _gapSeconds;
    private float _loadX;
    private bool _isLifting;
    private bool _isLoadOnGround;

    public BridgeCurve Curve { get; private set; }
    public bool IsComplete => _ants.Count >= _slotCount;

    private float SlotLength => Curve.Length / _slotCount;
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

    // 이미 한 번 붙인 개미는 뒤로 물러나 다음 개미에게 끝을 내준다.
    public Vector2 FindWaitPoint(int lane, bool hasFilled)
    {
        float distance = BuiltLength - (hasFilled ? (1 + (lane % WaitPlaceCount)) * WaitGap : 0f);

        return distance >= 0f
            ? Curve.FindPoint(distance)
            : _foot + new Vector2(distance, -WaitRowGap * (lane % 3));
    }

    // 달을 드는 동안 매 프레임 부른다.
    public void FollowLoad(float loadX, bool isOnGround)
    {
        _isLifting = true;
        _loadX = loadX;
        _isLoadOnGround = isOnGround;
    }

    public void Follow(float deltaSeconds)
    {
        _gapSeconds -= deltaSeconds;

        // 다 잇기 전에 들기 시작하면 달려온 무리가 남은 자리를 서둘러 채운다.
        if (_isLifting && !IsComplete && _gapSeconds <= 0f)
        {
            Fill(Curve.FindPoint(BuiltLength), AntEvolution.None);
            _gapSeconds = RushGapSeconds;
        }

        if (_isLoadOnGround)
        {
            ReleaseNext();
        }
        else if (_cheeringCount > 0)
        {
            RecallAll();
        }

        foreach (BridgeAntView ant in _ants)
        {
            ant.Follow(deltaSeconds, _loadX, Curve.IsOn(ant.Position));
        }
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
