using UnityEngine;

// 개미 한 마리가 놓는 자리로 다가가 고개를 숙이고 조각을 구멍이나 꿀단지개미에게 넘기는 동작을 맡는다.
public class AntDrop
{
    private const float DashSpeed = 8f;
    private const float DropSeconds = 0.2f;
    private const float DropTimeRatio = 0.35f;
    private const float ArriveDistance = 0.02f;
    private const float TouchDistance = 0.08f;

    private readonly AntBodyView _body;
    private readonly AntGlide _glide;
    private readonly AntCargo _cargo;
    private HoleView _hole;
    private HoneyPotAntView _receiver; // 조각을 구멍 대신 받아 줄 꿀단지개미다
    private float _ratio;
    private float _duration;
    private bool _isThrowing; // 놓는 자리가 차서 선 자리에서 던진다

    public bool IsDropping { get; private set; }

    public AntDrop(AntBodyView body, AntGlide glide, AntCargo cargo)
    {
        _body = body;
        _glide = glide;
        _cargo = cargo;
    }

    // 돌아갈 시간의 일부만 쓴다. 받아 줄 꿀단지개미가 없으면 receiver는 null이다.
    public void Start(HoleView hole, HoneyPotAntView receiver, double remainingSeconds)
    {
        IsDropping = true;
        _hole = hole;
        _receiver = receiver;
        _isThrowing = false;
        _ratio = 0f;
        _duration = Mathf.Max(0.01f, Mathf.Min(DropSeconds, (float)remainingSeconds * DropTimeRatio));
    }

    // 앞 절반은 고개를 숙이고, 조각을 놓은 뒤 든다. 옮겨 갈 자리를 돌려준다.
    public Vector2 Follow(HeistAntView ant, float deltaSeconds)
    {
        Vector2 point = FindPoint(ant);

        if (Vector2.Distance(ant.Foot, point) > ArriveDistance)
        {
            _glide.Face(point.x - ant.Foot.x > 0.01f ? 1f : -1f);
            _body.Walk();

            return Vector2.MoveTowards(ant.Foot, point, DashSpeed * deltaSeconds);
        }

        if (!_glide.IsNear(point + ant.Dodge, TouchDistance))
        {
            return point;
        }

        Vector2 goal = _receiver == null ? _hole.transform.position : _receiver.Position;
        _glide.Face(goal.x - point.x);
        _ratio += deltaSeconds / _duration;

        if (_ratio < 0.5f)
        {
            _body.Bow();
            return point;
        }

        _cargo.Drop(ant.MouthPosition, _hole, _receiver);

        if (_ratio >= 1f)
        {
            Finish(ant);
        }

        return point;
    }

    // 도중에 끝내도 조각은 반드시 넘긴다.
    public void Finish(HeistAntView ant)
    {
        _cargo.Drop(ant.MouthPosition, _hole, _receiver);
        _hole.LeaveDropPlace(ant);
        IsDropping = false;
        _receiver = null;
    }

    // 자리가 날 때까지 기다리면 돌아갈 시간이 모자란다. 자리가 없으면 가까운 개미는 던지고 먼 개미는 다가간다.
    private Vector2 FindPoint(HeistAntView ant)
    {
        if (_receiver != null || _isThrowing)
        {
            return ant.Foot;
        }

        if (_hole.TryTakeDropPlace(ant, out Vector2 place))
        {
            return place;
        }

        _isThrowing = _hole.IsNear(ant.Foot);

        return _isThrowing ? ant.Foot : place;
    }
}
