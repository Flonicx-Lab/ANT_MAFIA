using System.Collections.Generic;
using UnityEngine;

// 산 두 번째 구멍을 먼 장물 곁의 빈 땅에 뚫고, 미끄럼틀은 화면이 멀어져도 첫 구멍 곁의 같은 자리에 둔다.
public class MapGoodsView : MonoBehaviour
{
    private const float SecondHoleSize = 0.55f; // 첫 구멍에 대한 크기다
    private const float OpenSeconds = 0.35f;
    private const float LootMargin = 0.2f;
    // 정원의 장물과 거리의 주차 칸 사이다. 화면이 멀어지면 커지는 미끄럼틀보다 위쪽이다. 앞에서부터 장물이 없는 곳을 고른다.
    private static readonly Vector2[] s_secondHoleSpots = { new(3.9f, 3.4f), new(6.4f, 3f), new(1.4f, 3.2f) };
    // 첫 구멍 가운데에서 잰 자리다. 구멍 크기를 따라 밀린다.
    private static readonly Vector2 s_slideOffset = new(0.86f, -0.36f);

    [SerializeField] private HoleView _hole;
    [SerializeField] private HoleView _secondHole;
    [SerializeField] private SlideView _slide;

    private HeistManager _heist;
    private IReadOnlyList<LootBiteView> _loots;
    private float _holeOpenRatio;
    private float _slideOpenRatio;

    // 사지 않았으면 null이다.
    public HoleView SecondHole => _secondHole.gameObject.activeSelf ? _secondHole : null;
    public SlideView Slide => _slide.gameObject.activeSelf ? _slide : null;

    // 저장에서 이어 온 판은 이미 산 것을 처음부터 다 놓인 모습으로 둔다.
    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _holeOpenRatio = heist.Shop.Market.GetCount(ShopItem.SecondHole);
        _slideOpenRatio = heist.Shop.Market.GetCount(ShopItem.Slide);
        ShowBought();
    }

    // 산 프레임에 짐을 문 개미도 쓸 수 있게 개미보다 먼저 켠다.
    public void ShowBought()
    {
        if (SecondHole == null && _heist.Shop.Market.GetCount(ShopItem.SecondHole) > 0)
        {
            _secondHole.transform.position = PickSecondHoleSpot();
            _secondHole.gameObject.SetActive(true);
        }

        _slide.gameObject.SetActive(_heist.Shop.Market.GetCount(ShopItem.Slide) > 0);
    }

    // 첫 구멍의 크기와 화면 배율이 정해진 뒤 부른다.
    public void Place(float zoom, float holeRatio, Rect standArea)
    {
        Vector2 center = _hole.transform.position;

        if (SecondHole != null)
        {
            _holeOpenRatio = Mathf.MoveTowards(_holeOpenRatio, 1f, Time.deltaTime / OpenSeconds);
            float size = holeRatio * SecondHoleSize * Mathf.SmoothStep(0.1f, 1f, _holeOpenRatio);
            _secondHole.Resize(size, standArea);
            _hole.Places.ShareWith(_secondHole);
            _secondHole.Places.ShareWith(_hole);
        }

        if (Slide != null)
        {
            _slideOpenRatio = Mathf.MoveTowards(_slideOpenRatio, 1f, Time.deltaTime / OpenSeconds);
            _slide.Place(center + (s_slideOffset * holeRatio), Mathf.SmoothStep(0.1f, 1f, _slideOpenRatio) / zoom);
            _hole.MakeRoomFor(_slide);
        }
    }

    public void Avoid(IReadOnlyList<LootBiteView> loots)
    {
        _loots = loots;
        _secondHole.Places.Avoid(loots);
    }

    // 새 장물이 산 물건 위에 떨어지지 않게 한다. point는 장물 바닥의 가운데다.
    public bool Covers(Vector2 point, Vector2 size)
    {
        Rect loot = new(point.x - (size.x * 0.5f), point.y, size.x, size.y * 0.5f);

        return (SecondHole != null && Grow(_secondHole.Area).Overlaps(loot))
            || (Slide != null && Grow(_slide.Area).Overlaps(loot));
    }

    private Vector2 PickSecondHoleSpot()
    {
        foreach (Vector2 spot in s_secondHoleSpots)
        {
            if (!IsTaken(new Rect(spot - (_secondHole.Area.size * 0.5f), _secondHole.Area.size)))
            {
                return spot;
            }
        }

        return s_secondHoleSpots[0];
    }

    private bool IsTaken(Rect area)
    {
        foreach (LootBiteView loot in _loots)
        {
            Vector2 size = loot.WholeSize;
            Vector2 home = loot.Lift.HomePoint;

            if (area.Overlaps(new Rect(home.x - (size.x * 0.5f), home.y, size.x, size.y * 0.5f)))
            {
                return true;
            }
        }

        return false;
    }

    private static Rect Grow(Rect area)
    {
        return new Rect(area.position - (Vector2.one * LootMargin), area.size + (Vector2.one * (LootMargin * 2f)));
    }
}
