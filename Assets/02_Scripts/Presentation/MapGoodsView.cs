using System.Collections.Generic;
using UnityEngine;

// 산 두 번째 구멍과 미끄럼틀을 첫 구멍 둘레에 놓고, 화면이 멀어져도 구멍 곁의 같은 자리에 둔다.
public class MapGoodsView : MonoBehaviour
{
    private const float SecondHoleSize = 0.65f; // 첫 구멍에 대한 크기다
    private const float OpenSeconds = 0.35f;
    private const float LootMargin = 0.2f;
    // 첫 구멍 가운데에서 잰 자리다. 두 번째 구멍은 처음 화면의 거리이고 미끄럼틀은 구멍 크기를 따라 밀린다.
    private static readonly Vector2 s_secondHoleOffset = new(-1.24f, 1.3f);
    private static readonly Vector2 s_slideOffset = new(0.86f, -0.36f);

    [SerializeField] private HoleView _hole;
    [SerializeField] private HoleView _secondHole;
    [SerializeField] private SlideView _slide;

    private HeistGame _game;
    private float _holeOpenRatio;
    private float _slideOpenRatio;

    // 사지 않았으면 null이다.
    public HoleView SecondHole => _secondHole.gameObject.activeSelf ? _secondHole : null;
    public SlideView Slide => _slide.gameObject.activeSelf ? _slide : null;

    // 저장에서 이어 온 판은 이미 산 것을 처음부터 다 놓인 모습으로 둔다.
    public void Begin(HeistGame game)
    {
        _game = game;
        _holeOpenRatio = game.Market.GetCount(ShopItem.SecondHole);
        _slideOpenRatio = game.Market.GetCount(ShopItem.Slide);
        ShowBought();
    }

    // 산 프레임에 짐을 문 개미도 쓸 수 있게 개미보다 먼저 켠다.
    public void ShowBought()
    {
        _secondHole.gameObject.SetActive(_game.Market.GetCount(ShopItem.SecondHole) > 0);
        _slide.gameObject.SetActive(_game.Market.GetCount(ShopItem.Slide) > 0);
    }

    // 첫 구멍의 크기와 화면 배율이 정해진 뒤 부른다.
    public void Place(float zoom, float holeRatio, Rect standArea)
    {
        Vector2 center = _hole.transform.position;

        if (SecondHole != null)
        {
            _holeOpenRatio = Mathf.MoveTowards(_holeOpenRatio, 1f, Time.deltaTime / OpenSeconds);
            _secondHole.transform.position = center + (s_secondHoleOffset / zoom);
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

    public void Avoid(IReadOnlyList<LootBiteView> loots) => _secondHole.Places.Avoid(loots);

    // 새 장물이 산 물건 위에 떨어지지 않게 한다. point는 장물 바닥의 가운데다.
    public bool Covers(Vector2 point, Vector2 size)
    {
        Rect loot = new(point.x - (size.x * 0.5f), point.y, size.x, size.y * 0.5f);

        return (SecondHole != null && Grow(_secondHole.Area).Overlaps(loot))
            || (Slide != null && Grow(_slide.Area).Overlaps(loot));
    }

    private static Rect Grow(Rect area)
    {
        return new Rect(area.position - (Vector2.one * LootMargin), area.size + (Vector2.one * (LootMargin * 2f)));
    }
}
