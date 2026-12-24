using UnityEngine;

// 박자를 맞추면 원이 터지듯 퍼지고 붓 자국이 사방으로 튀며, 놓치면 어두운 원이 힘없이 처지는 모습을 그린다.
public class BeatBurst
{
    private const int StrokeCount = 12;
    private const float HitSeconds = 0.42f;
    private const float MissSeconds = 0.5f;
    private const float WeakestReach = 0.55f; // 원의 반지름에 곱한, 퍼지는 거리다
    private const float StrongestReach = 1.25f;
    private const float InnerRatio = 0.55f; // 뒤따르는 원이 앞선 원보다 덜 퍼진다
    private const float HitWidth = 0.3f;
    private const float StrokeWidth = 0.2f;
    private const float MissWidth = 0.16f;
    private const float MissShrink = 0.22f;
    private const float MissDrop = 0.35f;
    private const float MissWobble = 0.06f;
    private const float MissWobbleSpeed = 46f;

    private static readonly Color s_flashColor = new(1f, 0.92f, 0.62f);

    private readonly BrushRing _outer;
    private readonly BrushRing _inner;
    private readonly BrushRing[] _strokes = new BrushRing[StrokeCount];
    private readonly Color _hitColor;
    private readonly Color _missColor;
    private Vector2 _center;
    private float _radius;
    private float _viewRatio;
    private float _power;
    private float _sizeRatio = 1f;
    private float _age = float.MaxValue;
    private bool _isHit;

    public BeatBurst(Transform parent, Material material, Color hitColor, Color missColor)
    {
        _hitColor = hitColor;
        _missColor = missColor;
        _outer = new BrushRing("BurstRing", parent, material);
        _inner = new BrushRing("BurstInnerRing", parent, material);

        for (int i = 0; i < StrokeCount; i++)
        {
            _strokes[i] = new BrushRing("BurstStroke", parent, material);
        }
    }

    // power는 연달아 맞춘 만큼 0에서 1까지 오른다. sizeRatio는 퍼지는 거리와 굵기에 곱한다.
    public void Hit(float power, float sizeRatio)
    {
        _isHit = true;
        _sizeRatio = sizeRatio;
        _power = power;
        _age = 0f;
    }

    public void Miss()
    {
        _isHit = false;
        _age = 0f;
    }

    // 터진 자리는 그 순간의 원이다. 장물이 나아가도 따라가지 않는다.
    public void PlaceAt(Vector2 center, float radius, float viewRatio)
    {
        if (_age == 0f)
        {
            _center = center;
            _radius = radius;
            _viewRatio = viewRatio;
        }
    }

    public void Draw(float deltaSeconds)
    {
        float progress = _age / (_isHit ? HitSeconds : MissSeconds);
        _age += deltaSeconds;

        if (progress >= 1f)
        {
            HideAll();
        }
        else if (_isHit)
        {
            DrawHit(progress);
        }
        else
        {
            DrawMiss(progress);
        }
    }

    private void DrawHit(float progress)
    {
        float spread = 1f - ((1f - progress) * (1f - progress) * (1f - progress));
        float reach = _radius * Mathf.Lerp(WeakestReach, StrongestReach, _power) * _sizeRatio;
        float left = 1f - progress;
        var color = Color.Lerp(s_flashColor, _hitColor, progress * 5f);
        color.a = Mathf.Sqrt(left);
        float width = HitWidth * _viewRatio * (1f + _power) * _sizeRatio * left;
        _outer.DrawCircle(_center, _radius + (reach * spread), width, color);
        _inner.DrawCircle(_center, _radius + (reach * spread * InnerRatio), width * InnerRatio, color);

        for (int i = 0; i < StrokeCount; i++)
        {
            // 하나 걸러 길어 찍어 낸 듯 고르지 않다.
            float length = reach * (i % 2 == 0 ? 1f : InnerRatio);
            float angle = (i + 0.5f) * Mathf.PI * 2f / StrokeCount;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float tip = _radius + (reach * InnerRatio) + (length * spread);
            // 뿌리가 원 안으로 들어오면 톱니처럼 보인다.
            float tail = Mathf.Max(tip - (length * Mathf.Sqrt(left)), Mathf.Min(tip, _radius + (reach * spread)));
            float strokeWidth = StrokeWidth * _viewRatio * (1f + _power) * _sizeRatio * left;
            _strokes[i].DrawStroke(_center + (direction * tail), _center + (direction * tip), strokeWidth, color);
        }
    }

    private void DrawMiss(float progress)
    {
        _inner.Hide();
        System.Array.ForEach(_strokes, stroke => stroke.Hide());
        float wobble = Mathf.Sin(_age * MissWobbleSpeed) * MissWobble * (1f - progress) * _radius;
        Vector2 center = _center + new Vector2(wobble, -MissDrop * _radius * progress * progress);
        Color color = _missColor;
        color.a = 1f - (progress * progress);
        _outer.DrawCircle(center, _radius * (1f - (MissShrink * progress)), MissWidth * _viewRatio, color);
    }

    private void HideAll()
    {
        _outer.Hide();
        _inner.Hide();
        System.Array.ForEach(_strokes, stroke => stroke.Hide());
    }
}
