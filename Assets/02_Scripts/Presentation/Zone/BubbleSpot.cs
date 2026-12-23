using System.Collections.Generic;
using UnityEngine;

// 풍선이 가리면 안 되는 화면 자리를 피해 제자리에서 가장 가까운 곳을 찾는다.
public class BubbleSpot
{
    private readonly List<Rect> _keepClearAreas = new();
    private Vector2 _shift; // 비켜서느라 제자리에서 옮긴 만큼이다

    public bool IsShifted => _shift != Vector2.zero;

    // 새 말을 시작할 때 부른다. 한마디가 끝날 때까지는 비켜선 자리를 지켜 풍선이 오가지 않는다.
    public void Reset() => _shift = Vector2.zero;

    public void ClearAreas() => _keepClearAreas.Clear();

    public void KeepClear(Rect area) => _keepClearAreas.Add(area);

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

    private float MeasureCover(Rect place)
    {
        float cover = 0f;

        foreach (Rect area in _keepClearAreas)
        {
            float width = Mathf.Min(place.xMax, area.xMax) - Mathf.Max(place.xMin, area.xMin);
            float height = Mathf.Min(place.yMax, area.yMax) - Mathf.Max(place.yMin, area.yMin);
            cover += Mathf.Max(0f, width) * Mathf.Max(0f, height);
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
