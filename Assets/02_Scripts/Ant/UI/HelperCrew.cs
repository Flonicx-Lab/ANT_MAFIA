using System;
using System.Collections.Generic;
using UnityEngine;

// 산 수만큼 수금개미와 꿀단지개미를 세우고, 맡을 돈과 받을 짐을 겹치지 않게 나눈다.
public class HelperCrew : MonoBehaviour
{
    [SerializeField] private CollectorAntView _collectorPrefab;
    [SerializeField] private HoneyPotAntView _honeyPotPrefab;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private IncomeLineView _income;

    private readonly List<CollectorAntView> _collectors = new();
    private readonly List<HoneyPotAntView> _honeyPots = new();
    private Predicate<Vector2> _isTaken;
    private HeistManager _heist;
    private int _receiverIndex;

    public IReadOnlyList<CollectorAntView> Collectors => _collectors;
    public IReadOnlyList<HoneyPotAntView> HoneyPots => _honeyPots;

    // 꿀단지개미의 배에 있거나 배로 날아가는 돈이다.
    public decimal ArrivingAmount
    {
        get
        {
            decimal amount = 0m;

            foreach (HoneyPotAntView honeyPot in _honeyPots)
            {
                amount += honeyPot.ArrivingAmount;
            }

            return amount;
        }
    }

    private void Awake()
    {
        _isTaken = IsTaken;
    }

    // 이어 연 판의 개미는 구멍에서 나오는 모습 없이 제자리에 선다. 구멍의 크기가 정해진 뒤 부른다.
    public void Begin(HeistManager heist)
    {
        _heist = heist;
        SpawnBought(false);
    }

    public void Follow(float deltaSeconds)
    {
        SpawnBought(true);

        foreach (CollectorAntView collector in _collectors)
        {
            collector.Follow(deltaSeconds, _isTaken);
        }

        foreach (HoneyPotAntView honeyPot in _honeyPots)
        {
            honeyPot.Follow(deltaSeconds);
        }
    }

    // 꿀단지개미가 받은 짐마다 한 번 부른다. 받을 개미의 자리를 맡아 돌려주고, 모두 찼으면 null이다.
    public HoneyPotAntView FindReceiver()
    {
        HoneyPotAntView receiver = FindWithRoom();

        if (receiver != null)
        {
            receiver.Reserve();
        }

        return receiver;
    }

    private void SpawnBought(bool isEmerging)
    {
        while (_collectors.Count < _heist.Shop.Levels.GetCappedCount(HeistPurchase.Collector))
        {
            CollectorAntView collector = Instantiate(_collectorPrefab, transform);
            collector.Begin(_coins, _income, _collectors.Count);
            _collectors.Add(collector);

            if (isEmerging)
            {
                collector.EmergeAt(_hole.PickEmergePoint(), _hole.transform.position);
            }
        }

        while (_honeyPots.Count < _heist.Shop.Levels.GetCount(HeistPurchase.HoneyPot))
        {
            HoneyPotAntView honeyPot = Instantiate(_honeyPotPrefab, transform);
            honeyPot.Begin(_hole, _honeyPots.Count);
            _honeyPots.Add(honeyPot);
            _hole.ReserveHoneyPots(_honeyPots.Count);

            if (isEmerging)
            {
                honeyPot.EmergeAt(_hole.PickEmergePoint(), _hole.transform.position);
            }
        }
    }

    // 한 마리가 찰 때까지 몰아주고, 차면 다음 개미로 넘겨 모두가 번갈아 받는다.
    private HoneyPotAntView FindWithRoom()
    {
        for (int i = 0; i < _honeyPots.Count; i++)
        {
            int index = (_receiverIndex + i) % _honeyPots.Count;

            if (_honeyPots[index].HasRoom)
            {
                _receiverIndex = index;
                return _honeyPots[index];
            }
        }

        return null;
    }

    // 손 닿는 범위가 겹치면 같은 무더기로 본다.
    private bool IsTaken(Vector2 point)
    {
        foreach (CollectorAntView collector in _collectors)
        {
            if (collector.Target.HasValue && _coins.IsSamePile(collector.Target.Value, point))
            {
                return true;
            }
        }

        return false;
    }
}
