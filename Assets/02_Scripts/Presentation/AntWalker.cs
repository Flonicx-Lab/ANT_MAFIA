using UnityEngine;
using UnityEngine.Rendering;

// 장물을 나르지 않는 개미가 길을 따라 걷고, 방향과 크기와 그리는 순서를 맞추는 일을 맡는다.
public class AntWalker
{
    private const int OrderPerUnit = 100;

    private readonly AntBodyView _body;
    private readonly SortingGroup _sorting;
    private readonly AntGlide _glide;

    public AntRoute Route { get; } = new();
    public Vector2 Position { get; private set; }

    public AntWalker(AntBodyView body, SortingGroup sorting, float size)
    {
        _body = body;
        _sorting = sorting;
        _glide = new AntGlide(body, size);
    }

    public void PlaceAt(Vector2 position)
    {
        Position = position;
        _glide.PlaceAt(position);
        ApplyOrder();
    }

    // 구멍 속에서 뛰어나와 position에 내려선 뒤 걷는다.
    public void EmergeAt(Vector2 position, Vector2 holeCenter)
    {
        PlaceAt(position);
        _glide.EmergeFrom(holeCenter);
    }

    // 길 끝에 닿았으면 참이다.
    public bool Walk(float step)
    {
        if (_glide.IsEmerging)
        {
            return false;
        }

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

    public void Face(float direction) => _glide.Face(direction);

    // 이번 프레임의 자세를 정한 뒤 부른다. 다리는 실제로 나아간 만큼 움직인다.
    public void Present(float deltaSeconds)
    {
        if (deltaSeconds <= 0f)
        {
            return;
        }

        _glide.MoveTo(Position, deltaSeconds);
        _glide.Follow(Route, Vector2.zero, deltaSeconds);
        ApplyOrder();
        _body.Advance(deltaSeconds, _glide.LocalMovement);
    }

    private void ApplyOrder()
    {
        _sorting.sortingOrder = -Mathf.RoundToInt(_body.transform.position.y * OrderPerUnit);
    }
}
