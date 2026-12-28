using System.Collections.Generic;
using UnityEngine;

// 구멍 하나로 모이는 갈래들과, 갈래마다 개미가 겹치지 않게 서는 자리를 잡는다.
public class HolePlaces
{
    private const int Capacity = 62; // 일개미, 장수개미, 날개개미를 모두 산 수다
    private const int ArcStartDegrees = -8;
    private const int ArcEndDegrees = 188;
    private const int AsideDegrees = 90;
    private const int AsideStepDegrees = 5;
    private const float FarthestRing = 16f;
    private const float RingStep = 0.1f;
    // 아래는 모두 개미 발 사이의 거리다. 몸통이 겹치지 않는 값이다.
    private const float SlotWidth = 0.9f;
    private const float SlotHeight = 0.5f;
    private const float HoneyPotWidth = 1.2f; // 몸이 큰 장수개미가 서도 배를 덮지 않는 값이다
    private const float HoneyPotHeight = 0.75f;
    private const float EdgeMargin = 0.45f;
    private const float LootSideGap = 0.25f;
    private const float LootBelow = 0.25f;
    private const float LootAbove = 0.55f;
    private static readonly Vector2 s_ringRadius = new(1.8f, 1f); // 처음 크기 구멍의 안쪽 겹이다

    private readonly HoleView _hole;
    private readonly List<List<Vector2>> _files = new();
    private IReadOnlyList<LootBiteView> _loots;
    private Rect _standArea;
    private float _fittedRatio;
    private int _honeyPotCount;
    private HoleView _neighbor;
    private Vector2 _neighborCenter;
    private SlideView _slide;

    public int FileCount
    {
        get
        {
            if (_files.Count == 0)
            {
                BuildFiles();
            }

            return _files.Count;
        }
    }

    public HolePlaces(HoleView hole)
    {
        _hole = hole;
    }

    public int CountIn(int file) => _files[file].Count;

    // 0번이 구멍에 가장 가깝다. 같은 갈래에서는 번호가 줄면 늘 구멍 쪽으로 나아간다.
    public Vector2 Find(int file, int row) => _files[file][Mathf.Min(row, _files[file].Count - 1)];

    // 구멍까지의 거리를 지키며 옆으로 비켜설 가장 가까운 빈 땅이다. 없으면 선 자리다.
    public Vector2 FindAside(Vector2 from, IReadOnlyCollection<Vector2> takenPoints)
    {
        Vector2 offset = from - _hole.Center;

        for (int degrees = 0; degrees <= AsideDegrees; degrees += AsideStepDegrees)
        {
            Vector2 left = _hole.Center + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * offset);
            Vector2 right = _hole.Center + (Vector2)(Quaternion.Euler(0f, 0f, -degrees) * offset);

            if (IsAsideOpen(left, takenPoints))
            {
                return left;
            }

            if (IsAsideOpen(right, takenPoints))
            {
                return right;
            }
        }

        return from;
    }

    // 무리는 장물 자리를 덮지 않는다.
    public void Avoid(IReadOnlyList<LootBiteView> loots)
    {
        _loots = loots;
        _files.Clear();
    }

    // 구멍의 크기나 설 수 있는 범위가 달라졌을 때만 자리를 다시 잡는다.
    public void Fit(Rect standArea)
    {
        if (!Mathf.Approximately(_fittedRatio, _hole.SizeRatio) || standArea != _standArea)
        {
            _fittedRatio = _hole.SizeRatio;
            _standArea = standArea;
            _files.Clear();
        }
    }

    // 구멍이 둘이면 저마다 가까운 쪽 땅에만 무리를 세운다.
    public void ShareWith(HoleView neighbor)
    {
        if (_neighbor != neighbor || _neighborCenter != neighbor.Center)
        {
            _neighbor = neighbor;
            _neighborCenter = neighbor.Center;
            _files.Clear();
        }
    }

    public void MakeRoomFor(SlideView slide)
    {
        if (_slide != slide)
        {
            _slide = slide;
            _files.Clear();
        }
    }

    public void ReserveHoneyPots(int count)
    {
        _honeyPotCount = count;
        _files.Clear();
    }

    // 갈래마다 한 자리씩 안쪽부터 채워, 어느 갈래도 비지 않게 고르게 나눈다.
    private void BuildFiles()
    {
        List<float> rings = new();
        List<int> fileDegrees = ListFileDegrees();
        fileDegrees.ForEach(_ => rings.Add(0f));
        fileDegrees.ForEach(_ => _files.Add(new List<Vector2>()));

        for (int added = 0; added < Capacity;)
        {
            int addedBefore = added;

            for (int file = 0; file < fileDegrees.Count; file++)
            {
                added += TryAddPlace(file, fileDegrees[file], rings) ? 1 : 0;
            }

            if (added == addedBefore)
            {
                break;
            }
        }

        _files.RemoveAll(places => places.Count == 0);

        // 설 땅이 하나도 없으면 놓는 자리에 겹쳐 선다.
        if (_files.Count == 0)
        {
            _files.Add(new List<Vector2> { _hole.HeadPoint });
        }
    }

    // 맨 안쪽 겹에서 몸이 겹치지 않는 각도들이다.
    private List<int> ListFileDegrees()
    {
        List<int> fileDegrees = new();

        for (int degrees = ArcStartDegrees; degrees <= ArcEndDegrees; degrees += 2)
        {
            Vector2 point = FindRingPoint(degrees, 0f);

            if (!fileDegrees.Exists(other => IsWithin(FindRingPoint(other, 0f) - point, SlotWidth, SlotHeight)))
            {
                fileDegrees.Add(degrees);
            }
        }

        return fileDegrees;
    }

    private bool TryAddPlace(int file, int degrees, List<float> rings)
    {
        for (; rings[file] < FarthestRing; rings[file] += RingStep)
        {
            Vector2 point = FindRingPoint(degrees, rings[file]);

            if (IsOpen(point))
            {
                _files[file].Add(point);
                return true;
            }
        }

        return false;
    }

    private Vector2 FindRingPoint(int degrees, float ring)
    {
        float angle = degrees * Mathf.Deg2Rad;
        Vector2 radius = (s_ringRadius * _hole.SizeRatio) + (new Vector2(SlotWidth, SlotHeight) * ring);

        return _hole.Center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
    }

    private static bool IsWithin(Vector2 gap, float width, float height)
    {
        return Mathf.Abs(gap.x) < width && Mathf.Abs(gap.y) < height;
    }

    private bool IsAsideOpen(Vector2 point, IReadOnlyCollection<Vector2> takenPoints)
    {
        foreach (Vector2 taken in takenPoints)
        {
            if (IsWithin(taken - point, SlotWidth, SlotHeight))
            {
                return false;
            }
        }

        return IsGroundOpen(point);
    }

    private bool IsOpen(Vector2 point)
    {
        return !_files.Exists(places => places.Exists(place => IsWithin(place - point, SlotWidth, SlotHeight)))
            && IsGroundOpen(point);
    }

    private bool IsGroundOpen(Vector2 point)
    {
        if (point.x < _standArea.xMin + EdgeMargin || point.x > _standArea.xMax || point.y > _standArea.yMax)
        {
            return false;
        }

        if ((_slide != null && _slide.Area.Contains(point)) || IsNeighborCloser(point))
        {
            return false;
        }

        // 놓는 자리는 비워 둔다.
        if (IsWithin(_hole.HeadPoint - point, SlotWidth, SlotHeight))
        {
            return false;
        }

        for (int i = 0; i < _honeyPotCount; i++)
        {
            if (IsWithin(_hole.FindHoneyPotPoint(i) - point, HoneyPotWidth, HoneyPotHeight))
            {
                return false;
            }
        }

        foreach (LootBiteView loot in _loots)
        {
            // 이 구멍에 걸린 장물은 땅을 차지하지 않는다.
            if (loot.Loot.IsJammed)
            {
                continue;
            }

            Vector2 offset = point - (Vector2)loot.transform.position;
            float above = Mathf.Max(LootAbove, loot.WholeSize.y * 0.5f);

            if (Mathf.Abs(offset.x) < loot.WholeHalfWidth + LootSideGap && offset.y > -LootBelow && offset.y < above)
            {
                return false;
            }
        }

        return true;
    }

    // 두 무리의 경계에서 몸이 겹치지 않게 몸 하나만큼 비운다.
    private bool IsNeighborCloser(Vector2 point)
    {
        if (_neighbor == null)
        {
            return false;
        }

        float own = ((point - _hole.Center) / (s_ringRadius * _hole.SizeRatio)).magnitude;
        float other = ((point - _neighbor.Center) / (s_ringRadius * _neighbor.SizeRatio)).magnitude;

        return own + (SlotWidth * 0.5f / s_ringRadius.x) > other;
    }
}
