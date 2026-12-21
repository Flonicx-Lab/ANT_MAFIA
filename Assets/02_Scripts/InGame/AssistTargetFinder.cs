using System.Collections.Generic;
using UnityEngine;

// 누른 화면 위치에서 지휘를 받을 개미를 고른다.
public class AssistTargetFinder
{
    private const float SelectionRadiusPixels = 18f;

    private readonly Camera _camera;
    private readonly IReadOnlyList<CargoCarrier> _carriers;
    private readonly MergeQueue _mergeQueue;

    // 개미 목록은 RunDirector가 늘리고 줄이는 같은 목록을 읽는다.
    public AssistTargetFinder(Camera camera, IReadOnlyList<CargoCarrier> carriers, MergeQueue mergeQueue)
    {
        _camera = camera;
        _carriers = carriers;
        _mergeQueue = mergeQueue;
    }

    // 범위 안에서는 짐 든 개미를 먼저, 그다음 가까운 개미를 고른다.
    public CargoCarrier Find(Vector2 screenPosition)
    {
        Vector2 point = _camera.ScreenToWorldPoint(screenPosition);
        float screenRadius = SelectionRadiusPixels * 2f * _camera.orthographicSize / _camera.pixelHeight;
        CargoCarrier best = null;
        float bestDistance = float.MaxValue;

        foreach (CargoCarrier carrier in _carriers)
        {
            if (_mergeQueue.IsWaitingAtBurrow(carrier.SquadId))
            {
                continue;
            }

            float distance = Vector2.Distance(point, carrier.transform.position);
            bool isInRange = distance <= Mathf.Max(screenRadius, carrier.Motor.SelectionRadius);

            if (isInRange && IsBetterTarget(carrier, distance, best, bestDistance))
            {
                best = carrier;
                bestDistance = distance;
            }
        }

        return best;
    }

    private static bool IsBetterTarget(CargoCarrier carrier, float distance, CargoCarrier best, float bestDistance)
    {
        if (best == null || carrier.IsCarrying == best.IsCarrying)
        {
            return distance < bestDistance;
        }

        return carrier.IsCarrying;
    }
}
