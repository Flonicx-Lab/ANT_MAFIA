using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 다리가 된 개미 한 마리가 제자리에 매달리고, 달이 땅에 닿으면 풀려나와 길가에서 뛰며 축하하는 모습을 맡는다.
public class BridgeAntView : MonoBehaviour
{
    private const float ClimbSpeed = 4f;
    private const float TurnSpeed = 540f;
    private const float HopHeight = 0.45f;
    private const float HopSpeed = 7f;
    private const float HopPhaseGap = 1.3f; // 이웃이 번갈아 뛴다
    private const int UnderfootOrder = 40; // 위를 걷는 개미보다 뒤에 그린다

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SortingGroup _sorting;
    [SerializeField] private AntEvolutionView _evolution;

    private AntWalker _walker;
    private Vector2 _slot;
    private float _slotDegrees;
    private float _speed;
    private float _phase;
    private Vector2 _cheerPoint;

    public bool IsCheering { get; private set; }
    public bool IsAttached { get; private set; }
    public Vector2 Position => _walker.Position;
    public Vector2 Slot => _slot;

    // 달의 무게로 제자리에서 내려앉은 거리다.
    public float Sag { private get; set; }

    private void Awake()
    {
        _walker = new AntWalker(_body, _sorting, 1f);
        _body.ShowPieces(0);
    }

    // 막 다리에 닿은 개미의 자리에서 같은 장물을 걸치고 나타나 제자리로 붙는다.
    public void Begin(Vector2 from, AntEvolution evolution)
    {
        _evolution.Restore(evolution);
        _walker.PlaceAt(from);
    }

    public void TakeSlot(Vector2 slot, float degrees, int index)
    {
        _slot = slot;
        _slotDegrees = degrees;
        _phase = index * HopPhaseGap;
        _speed = ClimbSpeed;
        _walker.Route.Points.Add(slot);
    }

    public void SettleAtOnce()
    {
        IsAttached = true;
        _walker.Route.Clear();
        _walker.PlaceAt(_slot);
        transform.rotation = Quaternion.Euler(0f, 0f, _slotDegrees);
    }

    // path는 지금 자리에서 길가까지의 길이다.
    public void RunToCheer(IReadOnlyList<Vector2> path, float speed)
    {
        IsCheering = true;
        _cheerPoint = path[^1];
        Run(path, speed);
    }

    public void RunToSlot(IReadOnlyList<Vector2> path, float seconds)
    {
        IsCheering = false;
        Run(path, 0f);
        _speed = _walker.Route.CalculateLength(Position) / seconds;
    }

    public void Follow(float deltaSeconds, float loadX, bool isOnBridge)
    {
        _body.ShowShadow(IsCheering && !isOnBridge);
        _body.Stand();
        bool hasArrived = _walker.Walk(_speed * deltaSeconds);

        if (hasArrived && IsCheering)
        {
            Cheer(loadX);
        }
        else if (hasArrived)
        {
            IsAttached = true;
            _walker.PlaceAt(_slot + (Vector2.down * Sag));
            _walker.Face(1f);
        }

        _walker.Present(deltaSeconds);
        _evolution.Follow(deltaSeconds, AntState.Waiting);
        float degrees = hasArrived && !IsCheering ? _slotDegrees : 0f;
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, Quaternion.Euler(0f, 0f, degrees), TurnSpeed * deltaSeconds);

        if (!IsCheering)
        {
            _sorting.sortingOrder -= UnderfootOrder;
        }
    }

    private void Run(IReadOnlyList<Vector2> path, float speed)
    {
        _walker.Route.Clear();
        _walker.Route.Points.AddRange(path);
        _speed = speed;
    }

    private void Cheer(float loadX)
    {
        float hop = Mathf.Abs(Mathf.Sin((Time.time * HopSpeed) + _phase));
        _walker.PlaceAt(_cheerPoint + (Vector2.up * (hop * HopHeight)));
        _walker.Face(loadX - _cheerPoint.x);
        _body.Heave(hop);
    }
}
