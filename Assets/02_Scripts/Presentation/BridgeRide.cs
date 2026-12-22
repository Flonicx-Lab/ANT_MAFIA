using UnityEngine;

// 하늘의 장물이 다리를 타고 내려와 구멍까지 가는 자리와, 그동안 끌고 매달리는 개미의 자리를 정한다.
public class BridgeRide
{
    private const float BridgeShare = 0.5f; // 박자의 앞 절반은 다리, 뒤 절반은 땅이다
    private const float LandingShare = 0.12f; // 땅에 닿은 뒤 받치는 대형으로 바꾸는 동안이다
    private const int MaxPullerCount = 14;
    private const int FrontClingerCount = 6; // 더 앞에 두면 달이 개미에 묻힌다
    private const float PullerLead = 0.9f;
    private const float PullerGap = 0.42f;
    private const float PullerSide = 0.2f;
    private const float ClingLayerGap = 0.22f;
    private static readonly Vector2 s_mouthReach = new(-0.33f, 0.275f); // 왼쪽을 보는 개미의 발에서 입까지다

    private readonly MoonBridgeView _bridge;
    private readonly LootBiteView _loot;
    private readonly Vector2 _goal;
    private float _progress;

    // 0이면 아직 다리 위고, 1이면 땅의 대형으로 다 바뀌었다.
    public float GroundRatio => Mathf.Clamp01((_progress - BridgeShare) / LandingShare);

    public BridgeRide(MoonBridgeView bridge, LootBiteView loot, Vector2 goal)
    {
        _bridge = bridge;
        _loot = loot;
        _goal = goal;
    }

    // 0이면 하늘의 처음 자리, 1이면 구멍 앞이다.
    public Vector2 Move(float progress)
    {
        _progress = progress;
        BridgeCurve curve = _bridge.Curve;
        Vector2 point = progress < BridgeShare
            ? curve.FindPoint(curve.Length * (1f - (progress / BridgeShare)))
            : Vector2.Lerp(curve.Foot, _goal, (progress - BridgeShare) / (1f - BridgeShare));
        _bridge.FollowLoad(point.x, progress >= BridgeShare);

        return point;
    }

    // 앞의 몇 마리는 다리를 딛고 끌고, 나머지는 달 겉에 매달려 함께 내려온다.
    public Vector2 FindHold(int index, int count)
    {
        int pullerCount = CountPullers(count);

        return index < pullerCount ? FindPullPoint(index) : FindClingPoint(index - pullerCount);
    }

    // 앞에 못 매달린 개미는 달 뒤에서 받친다.
    public bool IsInFront(int index, int count) => index < CountPullers(count) + FrontClingerCount;

    private static int CountPullers(int count) => Mathf.Min(MaxPullerCount, count / 2);

    private Vector2 FindPullPoint(int index)
    {
        BridgeCurve curve = _bridge.Curve;
        float loadDistance = curve.Length * (1f - Mathf.Clamp01(_progress / BridgeShare));
        float distance = loadDistance - PullerLead - (index / 2 * PullerGap);
        float side = index % 2 == 0 ? PullerSide : -PullerSide;

        if (distance < 0f)
        {
            return Vector2.MoveTowards(curve.Foot, _goal, -distance) + (Vector2.up * side);
        }

        Vector2 across = Quaternion.Euler(0f, 0f, curve.FindDegrees(distance)) * Vector2.up;

        return curve.FindPoint(distance) + (across * side);
    }

    private Vector2 FindClingPoint(int index)
    {
        int layer = index / _loot.SlotCount;
        Vector2 shift = new Vector2(ClingLayerGap, ClingLayerGap) * layer;

        return _loot.FindContact(index % _loot.SlotCount) - s_mouthReach + shift;
    }
}
