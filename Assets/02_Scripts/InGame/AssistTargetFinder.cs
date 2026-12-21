using System.Collections.Generic;
using UnityEngine;

// 누른 화면 위치에서 한 번의 지휘를 받을 개미들을 고른다.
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

    // 굴에서 합성 짝을 기다리는 조는 움직이지 않으므로 세지 않는다.
    public int CountMoving()
    {
        int count = 0;

        foreach (CargoCarrier carrier in _carriers)
        {
            if (!_mergeQueue.IsWaitingAtBurrow(carrier.SquadId))
            {
                count++;
            }
        }

        return count;
    }

    // 누른 자리의 개미를 먼저 담고, 남은 수만큼 누른 자리에서 가까운 개미를 담는다.
    // 누른 자리에 개미가 없으면 아무도 담지 않는다. 같은 개미는 두 번 담지 않는다.
    public void FindTargets(Vector2 screenPosition, int count, List<CargoCarrier> targets)
    {
        targets.Clear();
        Vector2 point = _camera.ScreenToWorldPoint(screenPosition);
        CargoCarrier pressed = Find(point);

        if (pressed == null)
        {
            return;
        }

        targets.Add(pressed);

        while (targets.Count < count)
        {
            CargoCarrier nearest = FindNearestOther(point, targets);

            if (nearest == null)
            {
                return;
            }

            targets.Add(nearest);
        }
    }

    // 범위 안에서는 짐 든 개미를 먼저, 그다음 가까운 개미를 고른다.
    private CargoCarrier Find(Vector2 point)
    {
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

    private CargoCarrier FindNearestOther(Vector2 point, List<CargoCarrier> chosen)
    {
        CargoCarrier nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (CargoCarrier carrier in _carriers)
        {
            if (_mergeQueue.IsWaitingAtBurrow(carrier.SquadId) || chosen.Contains(carrier))
            {
                continue;
            }

            float distance = Vector2.Distance(point, carrier.transform.position);

            if (distance < nearestDistance)
            {
                nearest = carrier;
                nearestDistance = distance;
            }
        }

        return nearest;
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
