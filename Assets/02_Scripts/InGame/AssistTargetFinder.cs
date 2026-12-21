using System.Collections.Generic;
using UnityEngine;

// 한 자리를 기준으로 한 번의 지휘를 받을 개미들을 고른다.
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

    public Vector2 ConvertToWorld(Vector2 screenPosition) => _camera.ScreenToWorldPoint(screenPosition);

    // 굴에서 합성 짝을 기다리는 조는 움직이지 않는다.
    public bool IsMoving(CargoCarrier carrier) => !_mergeQueue.IsWaitingAtBurrow(carrier.SquadId);

    public int CountMoving()
    {
        int count = 0;

        foreach (CargoCarrier carrier in _carriers)
        {
            if (IsMoving(carrier))
            {
                count++;
            }
        }

        return count;
    }

    // 첫 대상을 먼저 담고, 남은 수만큼 기준 자리에서 가까운 개미를 담는다.
    // 첫 대상이 없으면 아무도 담지 않는다. 같은 개미는 두 번 담지 않는다.
    public void FillTargets(CargoCarrier lead, Vector2 center, int count, List<CargoCarrier> targets)
    {
        targets.Clear();

        if (lead == null)
        {
            return;
        }

        targets.Add(lead);

        while (targets.Count < count)
        {
            CargoCarrier nearest = FindNearestOther(center, targets);

            if (nearest == null)
            {
                return;
            }

            targets.Add(nearest);
        }
    }

    // 누를 수 있는 거리 안에서 고른다. 없으면 null이다.
    public CargoCarrier FindPressed(Vector2 point)
    {
        float screenRadius = SelectionRadiusPixels * 2f * _camera.orthographicSize / _camera.pixelHeight;

        return FindBest(point, screenRadius);
    }

    // 거리와 상관없이 모든 개미 중에서 고른다.
    public CargoCarrier FindBest(Vector2 point) => FindBest(point, float.PositiveInfinity);

    // 범위 안에서는 짐 든 개미를 먼저, 그다음 가까운 개미를 고른다.
    private CargoCarrier FindBest(Vector2 point, float radius)
    {
        CargoCarrier best = null;
        float bestDistance = float.MaxValue;

        foreach (CargoCarrier carrier in _carriers)
        {
            if (!IsMoving(carrier))
            {
                continue;
            }

            float distance = Vector2.Distance(point, carrier.transform.position);
            bool isInRange = distance <= Mathf.Max(radius, carrier.Motor.SelectionRadius);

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
            if (!IsMoving(carrier) || chosen.Contains(carrier))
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
