using System.Collections.Generic;
using UnityEngine;

// 풍선이 가리면 안 되는 화면 자리를 피해 제자리에서 가장 가까운 곳을 찾는다.
public class BubbleSpot
{
    private readonly List<Rect> _keepClearAreas = new();
    private readonly List<Circle> _keepClearCircles = new();
    private Vector2 _shift; // 비켜서느라 제자리에서 옮긴 만큼이다
    private bool _isSideChosen;
    private Rect _bounds;
    private float _gap;

    private struct Circle
    {
        public Vector2 Center;
        public float Radius;
    }

    // 풍선이 주인의 오른쪽 위에 서서 꼬리가 왼쪽에 있다.
    public bool IsMirrored { get; private set; }

    // 새 말을 시작할 때 부른다. 한마디가 끝날 때까지는 고른 자리를 지켜 풍선이 오가지 않는다.
    public void Reset(bool isRightFirst = false)
    {
        _shift = Vector2.zero;
        _isSideChosen = false;
        IsMirrored = isRightFirst;
    }

    // 곁에 설 때 들어가야 하는 화면과, 처음 설 때 비켜 두는 틈이다.
    public void SetRoom(Rect bounds, float gap)
    {
        _bounds = bounds;
        _gap = gap;
    }

    public void ClearAreas()
    {
        _keepClearAreas.Clear();
        _keepClearCircles.Clear();
    }

    public void KeepClear(Rect area) => _keepClearAreas.Add(area);

    public void KeepClear(Vector2 center, float radius)
    {
        _keepClearCircles.Add(new Circle { Center = center, Radius = radius });
    }

    // 묶음에서 지금 켜져 있는 것의 자리를 모두 비운다.
    public void KeepClear(RectTransform group)
    {
        foreach (RectTransform child in group)
        {
            if (child.gameObject.activeInHierarchy)
            {
                KeepClear(TipBubbleView.FindArea(child));
            }
        }
    }

    // 꼬리 끝을 point에 댄 채 왼쪽 위나 오른쪽 위에 선다. 가리는 것 없이 다 들어가야 참이다.
    // tail은 꼬리 쪽 아래 모서리에서 잰 꼬리 끝이다.
    public bool TryStandBeside(Vector2 point, Vector2 size, Vector2 tail, out Rect place)
    {
        place = FindBeside(point, size, tail);
        bool isClear = IsClear(place);

        if (!isClear && !_isSideChosen)
        {
            IsMirrored = !IsMirrored;
            Rect other = FindBeside(point, size, tail);
            isClear = IsClear(other);

            if (isClear)
            {
                place = other;
            }
            else
            {
                IsMirrored = !IsMirrored;
            }
        }

        _isSideChosen = true;

        return isClear;
    }

    // home은 풍선이 bounds 안에서 서고 싶은 자리다. 빈 곳이 없으면 가장 덜 가리는 자리를 고른다.
    public Rect Find(Rect home, Rect bounds, float gap)
    {
        home = Fit(home, bounds);
        Rect best = Fit(new Rect(home.position + _shift, home.size), bounds);

        if (MeasureCover(best) > 0f)
        {
            best = FindClearest(home, best, bounds, gap);
        }

        _shift = best.position - home.position;

        return best;
    }

    private Rect FindClearest(Rect home, Rect current, Rect bounds, float gap)
    {
        Rect best = current;

        foreach (Rect area in _keepClearAreas)
        {
            best = Choose(home, best, Fit(new Rect(home.x, area.yMax + gap, home.width, home.height), bounds));
            best = Choose(home, best,
                Fit(new Rect(home.x, area.yMin - gap - home.height, home.width, home.height), bounds));
            best = Choose(home, best,
                Fit(new Rect(area.xMin - gap - home.width, home.y, home.width, home.height), bounds));
            best = Choose(home, best, Fit(new Rect(area.xMax + gap, home.y, home.width, home.height), bounds));
        }

        return best;
    }

    private Rect Choose(Rect home, Rect best, Rect candidate)
    {
        float bestCover = MeasureCover(best);
        float cover = MeasureCover(candidate);

        if (!Mathf.Approximately(cover, bestCover))
        {
            return cover < bestCover ? candidate : best;
        }

        float distance = Vector2.Distance(candidate.position, home.position);

        return distance < Vector2.Distance(best.position, home.position) ? candidate : best;
    }

    private Rect FindBeside(Vector2 point, Vector2 size, Vector2 tail)
    {
        float left = IsMirrored ? tail.x : size.x - tail.x;

        return new Rect(point - new Vector2(left, tail.y), size);
    }

    // 처음에는 틈까지 비어야 선다. 선 뒤에는 닿을 때까지 버텨 조금 흔들린 장물에 말이 끊기지 않는다.
    private bool IsClear(Rect place)
    {
        float gap = _isSideChosen ? 0f : _gap;
        Rect room = new(place.position - (Vector2.one * gap), place.size + (Vector2.one * (gap * 2f)));

        return _bounds.Contains(place.min) && _bounds.Contains(place.max) && MeasureCover(room) == 0f;
    }

    private float MeasureCover(Rect place)
    {
        float cover = 0f;

        foreach (Rect area in _keepClearAreas)
        {
            float width = Mathf.Min(place.xMax, area.xMax) - Mathf.Max(place.xMin, area.xMin);
            float height = Mathf.Min(place.yMax, area.yMax) - Mathf.Max(place.yMin, area.yMin);
            cover += Mathf.Max(0f, width) * Mathf.Max(0f, height);
        }

        foreach (Circle circle in _keepClearCircles)
        {
            var nearest = Vector2.Max(place.min, Vector2.Min(circle.Center, place.max));
            float depth = circle.Radius - Vector2.Distance(nearest, circle.Center);
            cover += Mathf.Max(0f, depth) * place.height;
        }

        return cover;
    }

    private static Rect Fit(Rect place, Rect bounds)
    {
        place.x = Mathf.Clamp(place.x, bounds.xMin, bounds.xMax - place.width);
        place.y = Mathf.Clamp(place.y, bounds.yMin, bounds.yMax - place.height);

        return place;
    }
}
