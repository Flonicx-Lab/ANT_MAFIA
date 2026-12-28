using System;
using UnityEngine;
using UnityEngine.Rendering;

// 수금개미 한 마리가 가까운 돈 무더기로 걸어가 다 주울 때까지 고개를 숙여 줍는 모습을 맡는다.
public class CollectorAntView : MonoBehaviour
{
    private const float WalkSpeed = 5.5f; // 처음 화면에서 동전 땅의 끝에서 끝까지 1초 안에 닿는다
    private const float PickSeconds = 0.12f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SortingGroup _sorting;
    [SerializeField] private Transform _bag;
    [SerializeField] private float _size = 0.85f;
    [SerializeField] private float _mouthReach = 0.37f; // 발 가운데에서 턱까지의 가로 거리다

    private AntWalker _walker;
    private CoinFieldView _coins;
    private IncomeLineView _income;
    private int _index;
    private float _side = 1f;
    private float _bowSeconds;

    // 맡은 돈 무더기의 가운데다. 맡은 곳이 없으면 null이다.
    public Vector2? Target { get; private set; }

    private void Awake()
    {
        _walker = new AntWalker(_body, _sorting, _size);
        _body.ShowPieces(0);
    }

    public void Begin(CoinFieldView coins, IncomeLineView income, int index)
    {
        _coins = coins;
        _income = income;
        _index = index;
        _walker.PlaceAt(coins.FindRestPoint(index));
    }

    public void EmergeAt(Vector2 position, Vector2 holeCenter) => _walker.EmergeAt(position, holeCenter);

    // 다른 수금개미가 맡은 곳인지는 부르는 쪽이 답한다.
    public void Follow(float deltaSeconds, Predicate<Vector2> isTaken)
    {
        _body.Stand();
        ChooseTarget(isTaken);
        _walker.Route.Clear();
        _walker.Route.Points.Add(Target.HasValue ? FindStandPoint(Target.Value) : _coins.FindRestPoint(_index));

        if (!_walker.Walk(WalkSpeed * _coins.ViewRatio * deltaSeconds))
        {
            _bowSeconds = 0f;
        }
        else if (Target.HasValue)
        {
            Pick(deltaSeconds);
        }
        else
        {
            _body.Idle(Time.time + _index);
        }

        _walker.Present(deltaSeconds);
    }

    // 마우스가 먼저 주웠으면 다음 곳을 찾는다.
    private void ChooseTarget(Predicate<Vector2> isTaken)
    {
        if (Target.HasValue && _coins.HasLyingNear(Target.Value))
        {
            return;
        }

        _bowSeconds = 0f;
        Target = _coins.FindNearestPoint(_walker.Position, isTaken);

        if (!Target.HasValue)
        {
            return;
        }

        _side = _walker.Position.x < Target.Value.x ? 1f : -1f;

        // 화면 왼쪽 끝의 돈은 오른쪽에 서서 줍는다.
        if (FindStandPoint(Target.Value).x < _coins.Field.xMin)
        {
            _side = -1f;
        }
    }

    private Vector2 FindStandPoint(Vector2 target) => target + (Vector2.left * (_mouthReach * _size * _side));

    // 주울 몫이 아직 쌓이지 않았으면 고개를 숙인 채 기다린다. 다 주우면 ChooseTarget이 다음 곳을 찾는다.
    private void Pick(float deltaSeconds)
    {
        _walker.Face(_side);
        _body.Bow();
        _bowSeconds += deltaSeconds;

        if (_bowSeconds < PickSeconds)
        {
            return;
        }

        decimal received = _coins.CollectNear(Target.Value, _bag.position);

        if (received > 0m)
        {
            _income.Add(AntGuide.FindName(HeistPurchase.Collector), received);
            _bowSeconds = 0f;
        }
    }
}
