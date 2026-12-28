using System;
using UnityEngine;

// 산 장비를 산 순서대로 갈고리에 걸고, 가리키면 설명한다.
public class GearRackView : MonoBehaviour
{
    private const float SwingSeconds = 0.6f;
    private const float SwingDegrees = 24f;
    private const float SwingCount = 2f;
    // 암시장이 장비를 파는 순서이자 거는 순서다.
    private static readonly ShopItem[] s_items = { ShopItem.LeatherBag, ShopItem.SteelTeeth, ShopItem.WheelShoes };
    private static readonly string[] s_names = { "가죽 배낭", "강철 이빨", "바퀴 신발" };

    [SerializeField] private ClickArea[] _areas; // s_items 순서다. 원점이 갈고리에 걸린 곳이다

    private readonly float[] _swingAges = new float[s_items.Length];
    private HeistManager _heist;

    public bool HasGear => _heist.Shop.Market.GetCount(s_items[0]) > 0;

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        Array.Fill(_swingAges, SwingSeconds);
    }

    public void Follow(float deltaSeconds)
    {
        for (int i = 0; i < _areas.Length; i++)
        {
            bool isBought = _heist.Shop.Market.GetCount(s_items[i]) > 0;

            // 새로 걸린 장비도 한 번 흔들린다.
            if (isBought && !_areas[i].gameObject.activeSelf)
            {
                _swingAges[i] = 0f;
            }

            _areas[i].gameObject.SetActive(isBought);
            _swingAges[i] = Mathf.Min(_swingAges[i] + deltaSeconds, SwingSeconds);
            float progress = _swingAges[i] / SwingSeconds;
            float swing = Mathf.Sin(progress * Mathf.PI * 2f * SwingCount) * (1f - progress);
            _areas[i].transform.localRotation = Quaternion.Euler(0f, 0f, SwingDegrees * swing);
        }
    }

    // 마우스가 장비 위에 없으면 null이다.
    public string FindTip(Camera camera, out Transform target)
    {
        target = null;

        for (int i = 0; i < _areas.Length; i++)
        {
            if (!_areas[i].gameObject.activeSelf || !_areas[i].IsPointed(camera))
            {
                continue;
            }

            target = _areas[i].transform;

            return TipBubbleView.Compose(s_names[i], "모든 개미 착용 중");
        }

        return null;
    }
}
