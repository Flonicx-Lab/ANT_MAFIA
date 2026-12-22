using System;
using UnityEngine;

// 산 장비를 산 순서대로 갈고리에 걸고, 누른 장비를 다음 유형에 옮긴다.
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
    private Action[] _presses;
    private HeistGame _game;

    public bool HasGear => _game.Market.GetCount(s_items[0]) > 0;

    private void Awake()
    {
        _presses = new Action[] { () => Move(0), () => Move(1), () => Move(2) };
    }

    private void OnEnable()
    {
        for (int i = 0; i < _areas.Length; i++)
        {
            _areas[i].Pressed += _presses[i];
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < _areas.Length; i++)
        {
            _areas[i].Pressed -= _presses[i];
        }
    }

    public void Begin(HeistGame game)
    {
        _game = game;
        Array.Fill(_swingAges, SwingSeconds);
    }

    public void Follow(float deltaSeconds)
    {
        for (int i = 0; i < _areas.Length; i++)
        {
            bool isBought = _game.Market.GetCount(s_items[i]) > 0;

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
    public string FindTip(HideoutTipView tip, out Transform target)
    {
        target = null;

        for (int i = 0; i < _areas.Length; i++)
        {
            if (!_areas[i].gameObject.activeSelf || !tip.IsPointing(_areas[i]))
            {
                continue;
            }

            target = _areas[i].transform;
            ColonyAntKind? wearer = FindWearer(s_items[i]);
            string wearerName = wearer.HasValue ? AntGuide.FindName(wearer.Value) : null;

            return HideoutTipView.Compose(s_names[i], $"{wearerName}가 찼다\n누르면 다음 개미가 찬다");
        }

        return null;
    }

    private void Move(int index)
    {
        ColonyAntKind? wearer = FindWearer(s_items[index]);

        if (wearer.HasValue && _game.MoveEquipment(wearer.Value) == HeistFailure.None)
        {
            _swingAges[index] = 0f;
        }
    }

    private ColonyAntKind? FindWearer(ShopItem item)
    {
        for (ColonyAntKind kind = ColonyAntKind.Worker; kind <= ColonyAntKind.Winged; kind++)
        {
            if (_game.Market.HasEquipment(kind, item))
            {
                return kind;
            }
        }

        return null;
    }
}
