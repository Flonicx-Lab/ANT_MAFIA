using UnityEngine;

// 달 부하마다 하는 일의 자세를 엔진의 시계에 맞춰 정한다. 타격하는 때에 몸이 닿는다.
public class HenchmanWork
{
    private const int GroundOrderPerUnit = 100;
    private const int FrontOrder = 8; // 달보다 앞이다
    private const float FlyHalfHeight = 0.95f;
    private const float FlyArc = 1.6f;
    private const float FlyDash = 0.45f;
    private const float FlyReturnEnd = 0.35f; // 다음 한 번을 시작한 뒤 이때까지 돌아온다
    private const float MantisGap = 0.8f;
    private const float MantisRearDegrees = -13f;
    private const float MantisCutDegrees = 15f;
    private const float MantisStep = 0.5f;
    private const float RoachRunSeconds = 1.15f; // 땅 끝까지 쓸고 가는 시간이고, 오는 시간도 같다
    private const float RoachRestGap = 1.6f;
    private const float StagGap = 0.75f;
    private const float StagRunUp = 1.3f;
    private const float StagThrust = 0.45f; // 뿔이 달 밑으로 파고드는 거리다
    private const float StagLowerDegrees = -7f; // 오른쪽을 보고 뿔을 달 밑으로 숙인다
    private const float StagLiftDegrees = 11f;
    private const float MoonRaise = 0.42f;
    private const float MoonRaiseSeconds = 0.09f;
    private const float MoonFallSeconds = 0.65f;

    private readonly MoonBridgeView _bridge;
    private readonly HoleView _hole;
    private readonly CoinFieldView _coins;

    public LootBiteView Moon { private get; set; }

    private Vector2 HalfSize => Moon.RemainingSize * 0.5f;

    // 파리가 매달려 떼는 달의 왼쪽 위다.
    public Vector2 FlyContact => Moon.RemainingCenter + Vector2.Scale(HalfSize, new Vector2(-0.8f, 0.45f));

    // 낫이 박히는 달의 오른쪽이다.
    public Vector2 MantisContact => Moon.RemainingCenter + Vector2.Scale(HalfSize, new Vector2(0.72f, 0.25f));

    // 뿔이 닿는 달의 왼쪽 아래다.
    public Vector2 StagContact => Moon.RemainingCenter + Vector2.Scale(HalfSize, new Vector2(-0.75f, -0.55f));

    public HenchmanWork(MoonBridgeView bridge, HoleView hole, CoinFieldView coins)
    {
        _bridge = bridge;
        _hole = hole;
        _coins = coins;
    }

    public HenchmanPose Find(Henchman henchman, HenchmanJob job)
    {
        return henchman switch
        {
            Henchman.Fly => FindFly(job),
            Henchman.Mantis => FindMantis(job),
            Henchman.Roach => FindRoach(job),
            _ => FindStag(job)
        };
    }

    // 뿔이 받을 때마다 달이 번쩍 들렸다 내려앉는 높이다.
    public static float FindMoonRaise(HenchmanJob job)
    {
        if (!job.HasStruck)
        {
            return 0f;
        }

        float age = (float)(job.ElapsedSeconds - job.StrikeSeconds);

        return MoonRaise * Ease(age, 0f, MoonRaiseSeconds) * (1f - Ease(age, MoonRaiseSeconds, MoonFallSeconds));
    }

    // 조각을 문 파리는 구멍까지 나르고, 다음 조각을 떼러 돌아온다.
    private HenchmanPose FindFly(HenchmanJob job)
    {
        float elapsed = (float)job.ElapsedSeconds;
        float strike = (float)job.StrikeSeconds;
        Vector2 home = FlyContact + new Vector2(-FlyDash, -FlyHalfHeight);
        float hover = Mathf.Sin(Time.time * 9f) * 0.08f;
        var pose = new HenchmanPose { Foot = home, IsFacingRight = true, Order = Moon.ArtOrder + FrontOrder };

        if (job.HasStruck)
        {
            float age = elapsed - strike;
            float carry = Ease(age, 0f, (float)HenchmanCrew.FlyFlightSeconds);
            float back = FindFlyReturn(job, age);
            pose.IsFacingRight = back > 0f;
            pose.Foot = back > 0f ? Arc(_hole.Center, home, back) : Arc(home, _hole.Center, carry);
            pose.Degrees = back > 0f ? -8f : 10f;
        }
        else if (job.StrikeCount > 0 && elapsed < FlyReturnEnd)
        {
            pose.Foot = Arc(_hole.Center, home, FindFlyReturn(job, (float)job.PeriodSeconds - strike + elapsed));
            pose.Degrees = -8f;
        }
        else
        {
            // 달에 달라붙어 힘껏 당긴다.
            float grip = Ease(elapsed, strike - 0.2f, strike - 0.08f);
            pose.Foot = home + (Vector2.right * (FlyDash * grip));
            pose.Degrees = 6f * grip * Mathf.Sin(elapsed * 60f);
        }

        pose.Foot += Vector2.up * hover;

        return pose;
    }

    private HenchmanPose FindMantis(HenchmanJob job)
    {
        float elapsed = (float)job.ElapsedSeconds;
        float strike = (float)job.StrikeSeconds;
        float rear = Ease(elapsed, 0.2f, strike - 0.22f) * (1f - Ease(elapsed, strike - 0.12f, strike));
        float cut = Ease(elapsed, strike - 0.12f, strike) * (1f - Ease(elapsed, strike + 0.25f, strike + 0.7f));
        Vector2 foot = StandOnBridge(HalfSize.x + MantisGap - (MantisStep * cut));

        return new HenchmanPose
        {
            Foot = foot,
            Degrees = (MantisRearDegrees * rear) + (MantisCutDegrees * cut),
            Stretch = (0.1f * rear) - (0.08f * cut) + Breathe(),
            Order = Moon.ArtOrder + FrontOrder
        };
    }

    // 동전 땅을 왼쪽 끝까지 쓸고 제자리로 돌아온다.
    private HenchmanPose FindRoach(HenchmanJob job)
    {
        Rect field = _coins.Field;
        Vector2 home = new(field.xMax + RoachRestGap, field.center.y);
        float age = job.HasStruck ? (float)(job.ElapsedSeconds - job.StrikeSeconds) : 0f;
        float away = Ease(age, 0f, RoachRunSeconds);
        float back = Ease(age, RoachRunSeconds, RoachRunSeconds * 2f);
        float x = Mathf.Lerp(home.x, field.xMin, away - back);
        float crouch = job.IsWorking && !job.HasStruck ? Ease((float)job.ElapsedSeconds, 0f, 0.25f) : 0f;

        return new HenchmanPose
        {
            Foot = new Vector2(x, home.y),
            Stretch = (-0.12f * crouch) + (away == back ? Breathe() : 0f),
            IsFacingRight = back > 0f && back < 1f,
            Order = FindGroundOrder(home.y)
        };
    }

    // 물러섰다가 달려들어 뿔을 달 밑에 넣고 번쩍 든다.
    private HenchmanPose FindStag(HenchmanJob job)
    {
        float elapsed = (float)job.ElapsedSeconds;
        float strike = (float)job.StrikeSeconds;
        float back = Ease(elapsed, 0.15f, 0.65f) * (1f - Ease(elapsed, 0.72f, strike));
        float lift = Ease(elapsed, strike - 0.04f, strike + 0.1f) * (1f - Ease(elapsed, strike + 0.3f, strike + 0.8f));
        Vector2 foot = StandOnBridge((StagThrust * lift) - HalfSize.x - StagGap - (StagRunUp * back));

        return new HenchmanPose
        {
            Foot = foot,
            Degrees = FindSlope(foot) + (StagLowerDegrees * back) + (StagLiftDegrees * lift),
            Stretch = (-0.08f * back) + (0.1f * lift) + Breathe(),
            IsFacingRight = true,
            Order = FindGroundOrder(foot.y) + LootBiteView.SkyOrderBoost
        };
    }

    // 달 가운데에서 다리를 따라 잰 자리다. 오른쪽이 앞이다.
    public Vector2 StandOnBridge(float offset) => _bridge.FindPoint(_bridge.Curve.LoadLength + offset);

    public float FindSlope(Vector2 foot)
    {
        return _bridge.Curve.IsOn(foot) ? _bridge.Curve.FindDegrees(_bridge.Curve.FindDistance(foot)) : 0f;
    }

    public static int FindGroundOrder(float footY) => -Mathf.RoundToInt(footY * GroundOrderPerUnit);

    public static float Breathe() => Mathf.Sin(Time.time * 2.6f) * 0.025f;

    // age는 조각을 뗀 뒤 흐른 시간이다.
    private static float FindFlyReturn(HenchmanJob job, float age)
    {
        float end = (float)(job.PeriodSeconds - job.StrikeSeconds) + FlyReturnEnd;

        return Ease(age, (float)HenchmanCrew.FlyFlightSeconds, end);
    }

    private static Vector2 Arc(Vector2 from, Vector2 to, float ratio)
    {
        return Vector2.Lerp(from, to, ratio) + (Vector2.up * (FlyArc * Mathf.Sin(ratio * Mathf.PI)));
    }

    // age가 start와 end 사이를 지나는 만큼 0에서 1까지 부드럽게 오른다.
    private static float Ease(float age, float start, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, age));
    }
}
