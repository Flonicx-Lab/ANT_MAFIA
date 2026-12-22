using UnityEngine;
using UnityEngine.Rendering;

// 장물을 나르지 않는 개미가 길을 따라 걷고, 방향과 크기와 그리는 순서를 맞추는 일을 맡는다.
public class AntWalker
{
    private const float EmergeSeconds = 0.3f;
    private const float EmergeSize = 0.25f;
    private const int OrderPerUnit = 100;

    private readonly Transform _transform;
    private readonly AntBodyView _body;
    private readonly SortingGroup _sorting;
    private readonly float _size;
    private Vector2 _shownPosition;
    private float _emergeRatio = 1f;
    private float _side = 1f;

    public AntRoute Route { get; } = new();
    public Vector2 Position { get; private set; }

    public AntWalker(AntBodyView body, SortingGroup sorting, float size)
    {
        _transform = body.transform;
        _body = body;
        _sorting = sorting;
        _size = size;
    }

    public void PlaceAt(Vector2 position)
    {
        Position = position;
        _shownPosition = position;
        Apply();
    }

    // 구멍 속에서 작게 시작해 걸어 나온다.
    public void EmergeAt(Vector2 position)
    {
        _emergeRatio = 0f;
        PlaceAt(position);
    }

    // 길 끝에 닿았으면 참이다.
    public bool Walk(float step)
    {
        Position = Route.Walk(Position, step, out float direction);

        if (direction != 0f)
        {
            Face(direction);
        }

        if (Route.Points.Count == 0)
        {
            return true;
        }

        _body.Walk();

        return false;
    }

    public void Face(float direction)
    {
        float side = direction < 0f ? -1f : 1f;

        if (side != _side)
        {
            _side = side;
            _body.Turn();
        }
    }

    // 이번 프레임의 자세를 정한 뒤 부른다. 다리는 실제로 나아간 만큼 움직인다.
    public void Present(float deltaSeconds)
    {
        _emergeRatio = Mathf.MoveTowards(_emergeRatio, 1f, deltaSeconds / EmergeSeconds);
        Vector2 movement = Position - _shownPosition;
        _shownPosition = Position;
        Apply();
        _body.Advance(deltaSeconds, _transform.InverseTransformVector(movement));
    }

    private void Apply()
    {
        float size = _size * Mathf.Lerp(EmergeSize, 1f, _emergeRatio);
        _transform.position = Position;
        _transform.localScale = new Vector3(_side * size, size, 1f);
        _sorting.sortingOrder = -Mathf.RoundToInt(Position.y * OrderPerUnit);
    }
}
