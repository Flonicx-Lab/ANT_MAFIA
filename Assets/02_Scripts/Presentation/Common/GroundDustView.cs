using System.Collections.Generic;
using UnityEngine;

// 무거운 것이 땅에 부딪힌 자리에서 먼지를 양옆으로 낮게 밀어냈다가 되돌려 쓴다.
public class GroundDustView : MonoBehaviour
{
    private const float LifeSeconds = 0.35f;
    private const float PuffRatio = 0.7f; // 한쪽 먼지의 폭이다. 부딪힌 것의 폭이 1이다
    private const float LargestPuff = 3f; // 큰 장물의 먼지가 장물을 덮지 않게 한다
    private const float NearSide = 0.4f; // 가운데에서 잰, 먼지가 밀려나기 시작하는 곳과 멎는 곳이다
    private const float FarSide = 0.72f;
    private const float SizeSpread = 0.18f; // 양쪽이 찍어 낸 듯 같지 않게 한다
    private const float HeightRatio = 0.6f; // 물건을 가리지 않게 낮춘다
    private const float StartSize = 0.6f;
    private const float GroundDrop = 0.08f;
    private const float LandingGapSeconds = 0.5f;
    private const int LandingLimit = 3; // 한꺼번에 쏟을 때 먼지가 덩어리가 되지 않는 수다
    private const float StepSeconds = 0.6f;
    private const float StepHeightRatio = 0.42f; // 개미의 발을 덮지 않게 납작하게 깐다
    private const float StepDrift = 0.7f; // 폭에 곱한, 뒤로 흘러가는 거리다
    private const float StepAlpha = 0.7f;
    private const int OrderPerUnit = 100;
    private const int OrderDrop = 3; // 부딪힌 물건 바로 뒤다

    [SerializeField] private Sprite _sprite;

    [Header("땅의 색. 왼쪽부터 식탁, 텃밭, 거리, 밤 언덕이다")]
    [SerializeField] private float[] _groundEdges = { -1f, 5f, 17f }; // 다음 땅이 시작하는 x다
    [SerializeField]
    private Color[] _groundColors =
    {
        new(1f, 0.9f, 0.76f), new(0.86f, 0.86f, 0.66f), new(0.62f, 0.7f, 0.84f), new(0.46f, 0.6f, 0.72f)
    };

    private readonly List<Dust> _dusts = new();
    private readonly Queue<float> _landingTimes = new();

    private struct Dust
    {
        public SpriteRenderer Renderer;
        public Vector2 Foot;
        public float Side; // 왼쪽이면 음수이고, 크기는 부딪힌 것의 폭이다
        public float Scale;
        public float Age;
        public bool IsStep; // 발을 끌며 뒤로 깔리는 먼지다
        public Color Tint;
    }

    private void Update()
    {
        for (int i = 0; i < _dusts.Count; i++)
        {
            Advance(i, Time.deltaTime);
        }
    }

    // 잇달아 떨어진 장물은 앞의 몇 개만 먼지를 낸다.
    public void ShowLanding(Vector2 foot, float width)
    {
        while (_landingTimes.Count > 0 && Time.time - _landingTimes.Peek() > LandingGapSeconds)
        {
            _landingTimes.Dequeue();
        }

        if (_landingTimes.Count < LandingLimit)
        {
            _landingTimes.Enqueue(Time.time);
            Show(foot, width);
        }
    }

    public void Show(Vector2 foot, float width)
    {
        Puff(foot, -width, false);
        Puff(foot, width, false);
    }

    // 왼쪽으로 가는 개미의 발에서 오른쪽으로 낮게 깔려 흩어진다.
    public void ShowStep(Vector2 foot, float width) => Puff(foot, width, true);

    private Color FindGroundColor(float x)
    {
        int ground = 0;

        while (ground < _groundEdges.Length && x > _groundEdges[ground])
        {
            ground++;
        }

        return _groundColors[ground];
    }

    // 그림의 꼬리가 바깥으로 흐르게 왼쪽 먼지만 뒤집는다.
    private void Puff(Vector2 foot, float side, bool isStep)
    {
        int index = FindIdle();
        Dust dust = _dusts[index];
        dust.Foot = foot;
        dust.Side = side;
        dust.IsStep = isStep;
        dust.Tint = FindGroundColor(foot.x);
        float width = isStep ? side : Mathf.Min(LargestPuff, Mathf.Abs(side) * PuffRatio);
        dust.Scale = width * Random.Range(1f - SizeSpread, 1f + SizeSpread) / _sprite.bounds.size.x;
        dust.Age = 0f;
        dust.Renderer.flipX = side < 0f;
        dust.Renderer.sortingOrder = -Mathf.RoundToInt(foot.y * OrderPerUnit) - OrderDrop;
        dust.Renderer.enabled = true;
        _dusts[index] = dust;
        Advance(index, 0f);
    }

    private int FindIdle()
    {
        int index = _dusts.FindIndex(dust => !dust.Renderer.enabled);

        if (index >= 0)
        {
            return index;
        }

        SpriteRenderer renderer = new GameObject("GroundDust").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform);
        renderer.sprite = _sprite;
        _dusts.Add(new Dust { Renderer = renderer });

        return _dusts.Count - 1;
    }

    private void Advance(int index, float deltaSeconds)
    {
        Dust dust = _dusts[index];

        if (!dust.Renderer.enabled)
        {
            return;
        }

        dust.Age += deltaSeconds;
        float progress = Mathf.Clamp01(dust.Age / (dust.IsStep ? StepSeconds : LifeSeconds));
        float heightRatio = dust.IsStep ? StepHeightRatio : HeightRatio;
        float size = dust.Scale * Mathf.Lerp(StartSize, 1f, Mathf.Sqrt(progress));
        float halfHeight = _sprite.bounds.extents.y * size * heightRatio;
        dust.Renderer.transform.localScale = new Vector3(size, size * heightRatio, 1f);
        float shift = dust.Side * (dust.IsStep
            ? StepDrift * Mathf.Sqrt(progress)
            : Mathf.Lerp(NearSide, FarSide, Mathf.Sqrt(progress)));
        dust.Renderer.transform.position = dust.Foot + new Vector2(shift, halfHeight - (GroundDrop * dust.Scale));
        Color color = dust.Tint;
        color.a = (1f - (progress * progress)) * (dust.IsStep ? StepAlpha : 1f);
        dust.Renderer.color = color;
        dust.Renderer.enabled = progress < 1f;
        _dusts[index] = dust;
    }
}
