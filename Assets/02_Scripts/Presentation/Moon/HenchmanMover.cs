using UnityEngine;

// 달 부하 하나를 다음 차례의 자리로 옮기고, 걷는 동안 뒤뚱거리게 한다.
public class HenchmanMover
{
    private const float WorkSeconds = 0.8f;
    private const float GatherSeconds = 1.5f; // 가장 먼 바퀴벌레도 달이 들리기 전에 닿는다
    private const float ClimbSeconds = 0.26f;
    private const float StepOffSeconds = 0.4f;
    private const float ClimbArc = 1.4f;
    private const float FlyArc = 1f;
    private const float NearDistance = 0.3f; // 이보다 가까우면 걸어가지 않고 바로 자세를 바꾼다
    private const float SettleRatio = 0.85f; // 다 와 갈 때부터 다음 자세를 잡는다
    private const float WalkSpeed = 0.8f; // 이보다 빠르면 걷는 것이다
    private const float WaddleDegrees = 4.5f;
    private const float WaddleSpeed = 22f;
    private const float LongestStep = 0.1f;

    private readonly HenchmanView _view;
    private readonly bool _canFly;
    private readonly HenchmanRoute _route = new();
    private HenchmanStage? _stage; // 막 산 부하는 아직 없다
    private Vector2 _foot;
    private bool _isPlaced;
    private float _arriveSeconds; // 산 뒤 처음 가는 길에만 쓴다

    public HenchmanView View => _view;

    public HenchmanMover(HenchmanView view, bool canFly)
    {
        _view = view;
        _canFly = canFly;
    }

    // 산 단추 자리에서 튀어나와 일할 자리로 떠난다.
    public void Appear(Vector2 foot, float arriveSeconds)
    {
        _foot = foot;
        _isPlaced = true;
        _arriveSeconds = arriveSeconds;
        _view.Pop();
    }

    // 이어 연 판의 부하는 걸어오지 않고 바로 제자리에 있다. curve는 땅과 하늘을 잇는 다리다.
    public void Follow(HenchmanStage stage, HenchmanPose pose, BridgeCurve curve)
    {
        if (!_isPlaced)
        {
            _isPlaced = true;
            _foot = pose.Foot;
        }
        else if (_stage != stage && Vector2.Distance(_foot, pose.Foot) > NearDistance)
        {
            bool isJump = _canFly || stage is HenchmanStage.Trampling or HenchmanStage.Watching;
            _route.Begin(_foot, pose.Foot, isJump ? null : curve);
            float arc = _canFly ? FlyArc : ClimbArc;
            _route.SetPace(_stage == null ? _arriveSeconds : FindSeconds(stage), isJump ? arc : 0f);
        }

        _stage = stage;
        Vector2 previous = _foot;

        if (_route.IsMoving)
        {
            pose = Travel(pose, curve);
        }
        else
        {
            _view.Settle();
        }

        _foot = pose.Foot;
        float speed = Vector2.Distance(previous, _foot) / Mathf.Clamp(Time.deltaTime, 0.001f, LongestStep);

        if (!_canFly && stage != HenchmanStage.Trampling && speed > WalkSpeed)
        {
            pose.Degrees += WaddleDegrees * Mathf.Sin(Time.time * WaddleSpeed);
        }

        _view.Show(pose, !_canFly && stage != HenchmanStage.Trampling && !curve.IsOn(_foot));
    }

    private HenchmanPose Travel(HenchmanPose goal, BridgeCurve curve)
    {
        HenchmanPose pose = goal;
        pose.Foot = _route.Advance(goal.Foot, Time.deltaTime);
        float settled = Mathf.InverseLerp(SettleRatio, 1f, _route.Ratio);
        float slope = !_canFly && curve.IsOn(pose.Foot) ? curve.FindDegrees(curve.FindDistance(pose.Foot)) : 0f;
        pose.Degrees = Mathf.Lerp(slope, goal.Degrees, settled);
        pose.Stretch = 0f;

        if (Mathf.Abs(pose.Foot.x - _foot.x) > 0.001f && settled < 1f)
        {
            pose.IsFacingRight = pose.Foot.x > _foot.x;
        }

        return pose;
    }

    private static float FindSeconds(HenchmanStage stage)
    {
        return stage switch
        {
            HenchmanStage.Holding => GatherSeconds,
            HenchmanStage.Trampling => ClimbSeconds,
            HenchmanStage.Watching => StepOffSeconds,
            _ => WorkSeconds
        };
    }
}
