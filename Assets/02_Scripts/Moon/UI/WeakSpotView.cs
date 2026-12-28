using System.Collections.Generic;
using UnityEngine;

// 개미가 뜯는 달 위에 급소를 하나씩 띄우고, 누르면 그 자리를 크게 떼어 낸다. 놓쳐도 잃는 것이 없다.
public class WeakSpotView : MonoBehaviour
{
    private const float RestSeconds = 1.2f; // 떼어 낸 뒤 다음 급소가 뜰 때까지다
    private const float PopSeconds = 0.18f;
    private const float RadiusRatio = 0.17f; // 달의 폭에 곱한다
    private const float RingWidth = 0.26f; // 박자 원보다 굵다
    private const float BreathSeconds = 0.9f;
    private const float BreathRatio = 0.1f;
    private const float BurstPower = 0.4f;
    private const float ShakePixels = 6f; // 1280x720 기준이다
    private const int CrumbCount = 14;
    // 남은 달의 가운데에서 크기에 곱해 잰 자리다. 위부터 먹혀 들어가므로 아래쪽에 모은다.
    private static readonly Vector2[] s_places = { new(-0.2f, 0.1f), new(0.18f, -0.06f), new(-0.14f, -0.14f), new(0.2f, 0.1f) };

    [SerializeField] private RingPressArea _pressArea;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private Material _ringMaterial;
    [SerializeField] private Color _ringColor = new(1f, 0.45f, 0.62f, 1f);

    private BrushRing _ring;
    private BeatBurst _burst;
    private HeistManager _heist;
    private LootBiteView _moon;
    private float _age;
    private float _restSeconds;
    private int _placeIndex;

    private Vector2 Place => _moon.RemainingCenter + Vector2.Scale(s_places[_placeIndex], _moon.RemainingSize);

    private float Radius => _moon.WholeSize.x * RadiusRatio;

    private void Awake()
    {
        _ring = new BrushRing("WeakSpotRing", transform, _ringMaterial);
        _burst = new BeatBurst(transform, _ringMaterial, _ringColor, _ringColor);
    }

    private void OnEnable() => _pressArea.Pressed += OnPressAreaPressed;

    private void OnDisable() => _pressArea.Pressed -= OnPressAreaPressed;

    // 장물이 이번 프레임의 모습을 정한 뒤에 부른다.
    public void Follow(HeistManager heist, IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        _heist = heist;
        _moon = FindMoon(loots);
        _restSeconds -= deltaSeconds;
        _burst.Draw(deltaSeconds);

        // 박자를 맞추는 동안에는 누를 원이 하나만 보이게 한다.
        if (_moon == null || !_moon.Loot.IsReachable || !_moon.Loot.CanBeBitten
            || heist.Lift.BeatLoot != null || _restSeconds > 0f)
        {
            _age = 0f;
            _ring.Hide();
            _pressArea.Hide();
            return;
        }

        _age += deltaSeconds;
        float width = RingWidth * _zone.ViewRatio;
        float breath = 1f + (BreathRatio * Mathf.Sin(_age / BreathSeconds * Mathf.PI * 2f));
        float radius = Radius * breath * Mathf.SmoothStep(0f, 1f, _age / PopSeconds);
        _ring.DrawCircle(Place, radius, width, _ringColor);
        _pressArea.Show(Place, Radius + (width * 0.5f));
    }

    private void OnPressAreaPressed()
    {
        if (!_heist.Lift.RaidMoon())
        {
            return;
        }

        Vector2 place = Place;
        _moon.AddBite(place);
        _crumbs.Burst(place, _moon.GroundPoint.y, CrumbCount, _moon.CrumbColor);
        _burst.Hit(BurstPower, 1f);
        _burst.PlaceAt(place, Radius, _zone.ViewRatio);
        _zone.Shake(ShakePixels);
        SoundPlayer.Instance.PlayQuietly(SoundCue.Thump);
        _restSeconds = RestSeconds;
        _placeIndex = (_placeIndex + 1) % s_places.Length;
    }

    private static LootBiteView FindMoon(IReadOnlyList<LootBiteView> loots)
    {
        foreach (LootBiteView loot in loots)
        {
            if (loot.Loot.Kind == LootKind.Moon)
            {
                return loot;
            }
        }

        return null;
    }
}
