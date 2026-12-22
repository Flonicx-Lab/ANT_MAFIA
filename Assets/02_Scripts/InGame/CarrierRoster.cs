using System.Collections.Generic;
using UnityEngine;

// 현장 개미 오브젝트를 겹치지 않는 줄에 만들고, 구멍으로 함께 돌려보내며, 합성으로 사라진 조의 개미를 지운다.
public class CarrierRoster
{
    private const float LaneSpacing = 0.45f;
    private const int LaneCount = 5;
    private const float BurrowExitInterval = 0.12f;
    private const float BurrowExitTotal = 1f; // 개미가 많으면 전체가 이 안에 나오도록 간격을 줄인다

    private readonly List<CargoCarrier> _carriers = new();
    private readonly CargoCarrier _prefab;
    private readonly Transform _parent;

    public IReadOnlyList<CargoCarrier> Carriers => _carriers;

    public CarrierRoster(CargoCarrier prefab, Transform parent)
    {
        _prefab = prefab;
        _parent = parent;
    }

    // 가운데 줄부터 위아래로 번갈아 채워 개미가 겹쳐 보이지 않게 한다. 왕복 시작은 받은 쪽이 정한다.
    public CargoCarrier Spawn(Squad squad, out float laneOffset)
    {
        int lane = _carriers.Count % LaneCount;
        laneOffset = (lane + 1) / 2 * (lane % 2 == 0 ? -LaneSpacing : LaneSpacing);
        CargoCarrier carrier = Object.Instantiate(_prefab, _parent);
        carrier.Initialize(squad);
        _carriers.Add(carrier);

        return carrier;
    }

    // 전원을 출발 자리로 돌려보내고 구멍에서 한 마리씩 나오게 한다.
    public void ReturnToBurrow()
    {
        float interval = Mathf.Min(BurrowExitInterval, BurrowExitTotal / _carriers.Count);

        for (int i = 0; i < _carriers.Count; i++)
        {
            _carriers[i].Motor.ResetToStart();
            _carriers[i].Motor.LeaveBurrow(i * interval);
        }
    }

    public void Remove(int squadId)
    {
        for (int i = 0; i < _carriers.Count; i++)
        {
            if (_carriers[i].SquadId != squadId)
            {
                continue;
            }

            CargoCarrier carrier = _carriers[i];
            _carriers.RemoveAt(i);
            Object.Destroy(carrier.gameObject);
            return;
        }
    }
}
