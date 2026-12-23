using UnityEngine;

// 달 부하들이 달 둘레를 붙들고 함께 가고, 구멍에 걸린 달을 밟고, 다 넣은 뒤 구멍 곁에 서는 자세를 정한다.
public class HenchmanHold
{
    private const float FlyHalfHeight = 0.95f;
    private const int HeldOrderGap = 40; // 달을 받치는 개미보다 앞이다
    private const float StagFarSide = 0.75f; // 땅에서는 구멍 건너편에 서서 구멍을 밟지 않는다

    // 다리에서 달 가장자리부터 잰 거리다. 앞에서 받치는 사슴벌레만 음수 쪽에 선다.
    private static readonly float[] s_gaps = { 0f, 0.6f, 0.95f, 0.75f };
    // 땅에서 길을 가로질러 벌려 서는 거리다. 한 줄로 겹치지 않는다.
    private static readonly float[] s_sides = { 0f, 0.55f, -0.75f, 0f };
    private static readonly float[] s_stompPlaces = { 0.55f, 0.28f, -0.08f, -0.45f }; // 달 반폭에 곱한다
    // 달을 넣은 뒤 구멍 오른쪽 끝에서 잰 자리다. 모두 구멍을 본다.
    private static readonly Vector2[] s_watchOffsets =
    {
        new(3f, 2.4f), new(4.6f, 1.2f), new(6.2f, -1.9f), new(8.2f, 1.1f)
    };

    private readonly MoonBridgeView _bridge;
    private readonly HoleView _hole;

    public LootBiteView Moon { private get; set; }

    public HenchmanHold(MoonBridgeView bridge, HoleView hole)
    {
        _bridge = bridge;
        _hole = hole;
    }

    // 다리가 닿기 전에는 밑동 곁에서 기다린다.
    public HenchmanPose FindWaiting(Henchman henchman)
    {
        Vector2 foot = _bridge.Curve.Foot + new Vector2(-2f + ((int)henchman * 1.6f), -1.4f);

        return Stand(foot, true);
    }

    public HenchmanPose FindHolding(Henchman henchman)
    {
        Vector2 half = Moon.RemainingSize * 0.5f;

        if (henchman == Henchman.Fly)
        {
            Vector2 grip = Moon.RemainingCenter + Vector2.Scale(half, new Vector2(0.62f, 0.5f));

            return new HenchmanPose
            {
                Foot = grip + new Vector2(0f, (Mathf.Sin(Time.time * 11f) * 0.05f) - FlyHalfHeight),
                Degrees = 8f,
                Order = Moon.ArtOrder + HeldOrderGap
            };
        }

        bool isStag = henchman == Henchman.Stag;
        float offset = (half.x + s_gaps[(int)henchman]) * (isStag ? -1f : 1f);
        BridgeRide ride = Moon.Lift.Ride;
        float groundRatio = ride == null ? 0f : ride.GroundRatio;
        float distance = _bridge.Curve.LoadLength + offset;
        Vector2 onPath = ride == null ? _bridge.FindPoint(distance) : ride.FindHold(new Vector2(offset, 0f));
        float side = isStag ? _hole.Area.height * StagFarSide : s_sides[(int)henchman];
        Vector2 onGround = (Vector2)Moon.transform.position + new Vector2(offset, side);
        var foot = Vector2.Lerp(onPath, onGround, groundRatio);
        float slope = _bridge.Curve.IsOn(foot) ? _bridge.Curve.FindDegrees(_bridge.Curve.FindDistance(foot)) : 0f;

        return new HenchmanPose
        {
            Foot = foot,
            Degrees = (slope * (1f - groundRatio)) + (isStag ? -4f : 5f),
            Stretch = HenchmanWork.Breathe(),
            IsFacingRight = isStag,
            Order = isStag ? HenchmanWork.FindGroundOrder(foot.y) : Moon.ArtOrder + HeldOrderGap + (int)henchman
        };
    }

    // 개미와 같은 박자로 뛰어 밟는다.
    public HenchmanPose FindTrampling(Henchman henchman)
    {
        float x = Moon.RemainingCenter.x + (Moon.RemainingSize.x * 0.5f * s_stompPlaces[(int)henchman]);
        float hop = MoonStomp.JumpHeight * Moon.Lift.Stomp.Hop;

        return new HenchmanPose
        {
            Foot = new Vector2(x, Moon.FindTopY(x) + hop),
            Order = Moon.ArtOrder + 1 + (int)Henchman.Stag - (int)henchman, // 큰 사슴벌레가 맨 뒤다
            IsFacingRight = henchman == Henchman.Stag
        };
    }

    public HenchmanPose FindWatching(Henchman henchman)
    {
        Rect area = _hole.Area;
        Vector2 foot = new Vector2(area.xMax, area.center.y) + s_watchOffsets[(int)henchman];

        return Stand(foot, false);
    }

    private static HenchmanPose Stand(Vector2 foot, bool isFacingRight)
    {
        return new HenchmanPose
        {
            Foot = foot,
            Stretch = HenchmanWork.Breathe(),
            IsFacingRight = isFacingRight,
            Order = HenchmanWork.FindGroundOrder(foot.y)
        };
    }
}
