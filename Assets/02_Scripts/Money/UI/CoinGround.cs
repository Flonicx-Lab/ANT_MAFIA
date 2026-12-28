using UnityEngine;

// 돈이 누울 수 있는 땅이다. 창의 비율이 바뀌어도 돈이 화면 밖이나 상점 뒤에 눕지 않게 한다.
public class CoinGround
{
    private const float PlayRight = 0.68f; // 상점 기둥이 시작하는 곳이다
    private const float EdgeMargin = 0.35f; // 가장 넓은 돈의 절반보다 넓어 끝에서 잘리지 않는다
    // 주울 돈이 없는 수금개미가 서는 자리다. 구멍에서 잰 처음 화면의 거리다.
    private static readonly Vector2[] s_restOffsets =
    {
        new(2f, -1.35f), new(2.85f, -1.35f), new(1.6f, -0.85f), new(2.45f, -0.85f), new(-1.65f, -1.2f)
    };

    private readonly Camera _camera;
    private readonly Transform _hole;
    private readonly Rect _area;
    private readonly float _homeX;
    private readonly float _homeSize;
    private float _keptRatio = 1f;
    private float _keptAspect;

    // 처음 화면에서 보이는 땅의 왼쪽과 오른쪽 끝이다. 구역이 넓어져도 구멍에서 같은 비율로 벌어진다.
    private float ViewLeft => _homeX - (_homeSize * _camera.aspect) + EdgeMargin;
    private float ViewRight => _homeX + (_homeSize * _camera.aspect * ((PlayRight * 2f) - 1f)) - EdgeMargin;

    // 지금 화면에서 돈이 눕는 땅이다.
    public Rect Field
    {
        get
        {
            Vector2 min = Spread(new Vector2(Mathf.Max(_area.xMin, ViewLeft), _area.yMin), _keptRatio);
            Vector2 max = Spread(new Vector2(Mathf.Min(_area.xMax, ViewRight), _area.yMax), _keptRatio);

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }

    // 구역의 화면으로 옮기기 전에 만들어야 처음 화면을 잰다.
    public CoinGround(Camera camera, Transform hole, Rect area)
    {
        _camera = camera;
        _hole = hole;
        _area = area;
        _homeX = camera.transform.position.x;
        _homeSize = camera.orthographicSize;
        _keptAspect = camera.aspect;
    }

    // 화면이 넓어졌거나 창의 비율이 바뀌었으면 참이다. factor는 누운 돈을 구멍에서 벌릴 비율이다.
    public bool TryResize(float viewRatio, out float factor)
    {
        factor = viewRatio / _keptRatio;
        bool isResized = !Mathf.Approximately(factor, 1f) || !Mathf.Approximately(_camera.aspect, _keptAspect);
        _keptRatio = viewRatio;
        _keptAspect = _camera.aspect;

        return isResized;
    }

    // 여유만큼 땅 끝에서 떨어진 곳을 고른다.
    public Vector2 Pick(float margin)
    {
        float left = Mathf.Max(_area.xMin, ViewLeft) + margin;
        float right = Mathf.Max(left, _area.xMax - margin);
        Vector2 point = new(Random.Range(left, right), Random.Range(_area.yMin, _area.yMax));

        return Spread(point, _keptRatio);
    }

    // 화면 밖이나 상점 뒤로 나간 자리를 끝으로 당긴다.
    public Vector2 Keep(Vector2 point)
    {
        float holeX = _hole.position.x;
        float left = holeX + ((ViewLeft - holeX) * _keptRatio);
        float right = holeX + ((ViewRight - holeX) * _keptRatio);

        return new Vector2(Mathf.Clamp(point.x, left, right), point.y);
    }

    // 구멍에서 같은 비율로 벌려 화면에서 같은 곳에 둔다.
    public Vector2 Spread(Vector2 point, float factor)
    {
        Vector2 hole = _hole.position;

        return hole + ((point - hole) * factor);
    }

    public Vector2 FindRestPoint(int index, float viewRatio)
    {
        return (Vector2)_hole.position + (s_restOffsets[index] * viewRatio);
    }

    // 선분에서 점까지의 가장 짧은 거리다.
    public static float CalculateDistance(Vector2 point, Vector2 from, Vector2 to)
    {
        Vector2 path = to - from;
        float ratio = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, path) / path.sqrMagnitude) : 0f;

        return Vector2.Distance(point, from + (path * ratio));
    }
}
