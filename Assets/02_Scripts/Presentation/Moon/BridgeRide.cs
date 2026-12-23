using UnityEngine;

// 하늘의 장물이 다리를 타고 내려와 구멍까지 가는 자리와, 그 길을 함께 딛는 개미의 자리를 정한다.
public class BridgeRide
{
    private const float LandingLength = 7f; // 땅에 닿은 뒤 다른 장물과 같은 대형으로 모이는 거리다
    private const float SlopeReach = 1.5f; // 장물의 폭만큼 앞뒤를 함께 봐서 꺾인 곳에서 덜컥 돌지 않는다
    private const int SlopeSamples = 5;
    private const float PullerGap = 0.42f;
    private const float PullerSide = 0.17f;

    private readonly MoonBridgeView _bridge;
    private readonly Vector2 _goal;
    private readonly float _totalLength;
    private float _distance; // 밑동부터 잰 장물의 자리다. 땅에서는 0보다 작다

    // 0이면 아직 다리 위고, 1이면 땅의 대형으로 다 바뀌었다.
    public float GroundRatio => Mathf.Clamp01(-_distance / LandingLength);

    // 딛고 있는 길의 기울기다.
    public float Degrees
    {
        get
        {
            float sum = 0f;

            for (int i = 0; i < SlopeSamples; i++)
            {
                float reach = Mathf.Lerp(-SlopeReach, SlopeReach, i / (SlopeSamples - 1f));
                sum += FindDegrees(_distance + reach);
            }

            return sum / SlopeSamples;
        }
    }

    public BridgeRide(MoonBridgeView bridge, Vector2 goal)
    {
        _bridge = bridge;
        _goal = goal;
        _totalLength = bridge.Curve.LoadLength + Vector2.Distance(bridge.Curve.Foot, goal);
    }

    // progress가 0이면 하늘의 처음 자리, 1이면 구멍 앞이다. weight는 개미에게 실린 무게로 0에서 1까지다.
    public Vector2 Move(float progress, float weight)
    {
        _distance = _bridge.Curve.LoadLength - (_totalLength * progress);
        _bridge.FollowLoad(FindPathPoint(_distance), _distance, weight);

        return FindPathPoint(_distance);
    }

    // offset의 x는 길을 따라 장물 뒤로, y는 길을 가로질러 잰 거리다.
    public Vector2 FindHold(Vector2 offset)
    {
        float distance = _distance + offset.x;
        Vector2 across = Quaternion.Euler(0f, 0f, FindDegrees(distance)) * Vector2.up;

        return FindPathPoint(distance) + (across * offset.y);
    }

    // 장물 앞에서 두 줄로 끄는 자리다. halfWidth는 장물 반폭이다.
    public Vector2 FindPull(int index, float halfWidth)
    {
        float lead = halfWidth + ((1 + (index / 2)) * PullerGap);

        return FindHold(new Vector2(-lead, index % 2 == 0 ? -PullerSide : PullerSide));
    }

    private float FindDegrees(float distance) => distance > 0f ? _bridge.Curve.FindDegrees(distance) : 0f;

    private Vector2 FindPathPoint(float distance)
    {
        return distance > 0f
            ? _bridge.FindPoint(distance)
            : Vector2.MoveTowards(_bridge.Curve.Foot, _goal, -distance);
    }
}
