using System.Collections.Generic;
using UnityEngine;

// 현장 개미 오브젝트를 겹치지 않는 줄에 만들고, 합성으로 사라진 조의 개미를 지운다.
public class CarrierRoster
{
    private const float LaneSpacing = 0.45f;
    private const int LaneCount = 5;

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
    public CargoCarrier Spawn(int squadId, AntKind kind, out float laneOffset)
    {
        int lane = _carriers.Count % LaneCount;
        laneOffset = (lane + 1) / 2 * (lane % 2 == 0 ? -LaneSpacing : LaneSpacing);
        CargoCarrier carrier = Object.Instantiate(_prefab, _parent);
        carrier.Initialize(squadId, kind);
        _carriers.Add(carrier);

        return carrier;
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
