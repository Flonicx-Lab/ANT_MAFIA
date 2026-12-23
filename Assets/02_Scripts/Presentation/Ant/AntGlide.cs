using UnityEngine;

// 개미 한 마리의 몸이 정해진 자리를 관성 있게 따라가고, 돌아서고, 구멍에서 뛰어나오게 한다.
public class AntGlide
{
    private const float SmoothSeconds = 0.11f;
    private const float LeadSeconds = 0.07f;
    private const float RideSeconds = 0.08f;
    private const float TurnSeconds = 0.16f;
    private const float ThinnestTurn = 0.45f; // 더 얇으면 종잇장처럼 보인다
    private const float EmergeSeconds = 0.42f;
    private const float EmergeDepth = 0.25f; // 작아진 몸이 앞 테두리를 넘지 않는 깊이다
    private const float EmergePeakRatio = 0.6f;
    private const float HopHeight = 0.35f;
    private const float EmergeSize = 0.35f;

    private readonly Transform _transform;
    private readonly AntBodyView _body;
    private readonly float _size;
    private Vector2 _foot;
    private Vector2 _position; // 길 위의 정해진 자리다
    private float _speed;
    private float _speedChange;
    private Vector2 _velocity;
    private Vector2 _rideOffset;
    private Vector2 _rideVelocity;
    private Vector2 _emergeFrom;
    private bool _isRiding;
    private float _emergeRatio = 1f;
    private float _facing = 1f;

    public float Side { get; private set; } = 1f;
    public bool IsEmerging => _emergeRatio < 1f;

    public AntGlide(AntBodyView body, float size)
    {
        _transform = body.transform;
        _body = body;
        _size = size;
    }

    public bool IsNear(Vector2 point, float distance) => Vector2.Distance(_foot, point) <= distance;

    public void PlaceAt(Vector2 position)
    {
        _foot = position;
        _position = position;
        _speed = 0f;
        _speedChange = 0f;
        _velocity = Vector2.zero;
        _isRiding = false;
        Apply(1f);
    }

    public void EmergeFrom(Vector2 holeCenter)
    {
        _emergeRatio = 0f;
        _emergeFrom = holeCenter + (Vector2.down * (EmergeDepth * _size));
        _body.Shade(1f);
        Apply(1f);
    }

    public void SkipEmerging()
    {
        _emergeRatio = 1f;
        _body.Shade(0f);
    }

    public void Face(float direction) => Side = direction < 0f ? -1f : 1f;

    // 이번 프레임에 정해진 자리다. Follow나 Ride 앞에 부른다.
    public void MoveTo(Vector2 position, float deltaSeconds)
    {
        float speed = Vector2.Distance(position, _position) / deltaSeconds;
        _speed = Mathf.SmoothDamp(_speed, speed, ref _speedChange, LeadSeconds, Mathf.Infinity, deltaSeconds);
        _position = position;
    }

    // 출발하면 서서히 빨라지고, 꺾이면 둥글게 돌고, 닿기 전에 느려진다.
    // 지금 빠르기만큼 앞을 보고 따라가야 몸이 늦지 않는다.
    public void Follow(AntRoute route, Vector2 dodge, float deltaSeconds, float sizeRatio = 1f)
    {
        _isRiding = false;
        Vector2 previous = _foot;
        Vector2 goal = route.FindAhead(_position, _speed * SmoothSeconds) + dodge;
        _foot = Vector2.SmoothDamp(_foot, goal, ref _velocity, SmoothSeconds, Mathf.Infinity, deltaSeconds);
        Present(previous, deltaSeconds, sizeRatio);
    }

    // 장물이나 다리처럼 떨어지면 안 되는 것에 붙는다. 처음의 어긋남만 서서히 없앤다.
    public void Ride(Vector2 dodge, float deltaSeconds, float sizeRatio = 1f)
    {
        Vector2 goal = _position + dodge;

        if (!_isRiding)
        {
            _isRiding = true;
            _rideOffset = _foot - goal;
            _rideVelocity = Vector2.zero;
        }

        Vector2 previous = _foot;
        _rideOffset = Vector2.SmoothDamp(
            _rideOffset, Vector2.zero, ref _rideVelocity, RideSeconds, Mathf.Infinity, deltaSeconds);
        _foot = goal + _rideOffset;
        _velocity = (_foot - previous) / deltaSeconds;
        Present(previous, deltaSeconds, sizeRatio);
    }

    // 몸이 나아간 만큼을 개미가 보는 쪽 기준으로 바꾼 값이다. 얇아진 폭으로 나누면 다리가 찢어진다.
    public Vector2 LocalMovement { get; private set; }

    private void Present(Vector2 previous, float deltaSeconds, float sizeRatio)
    {
        AdvanceEmerging(deltaSeconds);
        float turned = Mathf.MoveTowards(_facing, Side, 2f * deltaSeconds / TurnSeconds);

        if (turned * _facing <= 0f && turned != 0f)
        {
            _body.Turn();
        }

        // 정확히 0이면 다음 프레임에 넘어간다.
        _facing = turned == 0f ? Side * 0.001f : turned;
        Vector2 movement = Quaternion.Inverse(_transform.rotation) * (_foot - previous);
        LocalMovement = new Vector2(movement.x * Mathf.Sign(_facing), movement.y) / (_size * sizeRatio);
        Apply(sizeRatio);
    }

    private void AdvanceEmerging(float deltaSeconds)
    {
        if (!IsEmerging)
        {
            return;
        }

        _emergeRatio = Mathf.MoveTowards(_emergeRatio, 1f, deltaSeconds / EmergeSeconds);
        _body.Shade(1f - Mathf.SmoothStep(0f, 1f, _emergeRatio / EmergePeakRatio));
    }

    private void Apply(float sizeRatio)
    {
        float width = Mathf.Sign(_facing) * Mathf.Max(ThinnestTurn, Mathf.Sin(Mathf.Abs(_facing) * Mathf.PI * 0.5f));
        float size = _size * sizeRatio * Mathf.Lerp(EmergeSize, 1f, _emergeRatio / EmergePeakRatio);
        _transform.position = IsEmerging ? FindHopPoint() : _foot;
        _transform.localScale = new Vector3(width * size, size, 1f);
    }

    // 힘차게 솟아 테두리 위에서 느려지고, 점점 빨리 내려앉는다.
    private Vector2 FindHopPoint()
    {
        float peak = _foot.y + HopHeight;
        float rise = Mathf.Clamp01(_emergeRatio / EmergePeakRatio);
        float fall = Mathf.Clamp01((_emergeRatio - EmergePeakRatio) / (1f - EmergePeakRatio));
        float height = _emergeRatio < EmergePeakRatio
            ? Mathf.Lerp(_emergeFrom.y, peak, 1f - ((1f - rise) * (1f - rise)))
            : Mathf.Lerp(peak, _foot.y, fall * fall);

        return new Vector2(Mathf.Lerp(_emergeFrom.x, _foot.x, _emergeRatio), height);
    }
}
