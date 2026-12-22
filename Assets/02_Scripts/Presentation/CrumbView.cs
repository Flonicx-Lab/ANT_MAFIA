using System.Collections.Generic;
using UnityEngine;

// 문 자리에서 튄 부스러기가 바닥에 떨어져 사라지는 모습을 보여 준다.
public class CrumbView : MonoBehaviour
{
    private const float Gravity = 9f;
    private const float LifeSeconds = 0.8f;
    private const float FadeSeconds = 0.3f;
    private const int FlyingOrder = 2000;
    private const int OrderPerUnit = 100;
    private const int LandedOrderDrop = 30;
    private const int TearCount = 4;
    private const float TearSize = 2f;

    [SerializeField] private Sprite[] _sprites;
    [SerializeField] private float _size = 0.065f;

    private readonly List<Crumb> _crumbs = new();

    private struct Crumb
    {
        public SpriteRenderer Renderer;
        public Color Color;
        public Vector2 Velocity;
        public float GroundY;
        public float Age;
    }

    private void Update()
    {
        for (int i = 0; i < _crumbs.Count; i++)
        {
            Advance(i, Time.deltaTime);
        }
    }

    public void Burst(Vector2 position, float groundY, int count, Color tint)
    {
        for (int i = 0; i < count; i++)
        {
            Throw(position, groundY, _size, tint);
        }
    }

    // 뜯기는 순간에는 적고 큰 부스러기가 튄다.
    public void Tear(Vector2 position, float groundY, Color tint)
    {
        for (int i = 0; i < TearCount; i++)
        {
            Throw(position, groundY, _size * TearSize, tint);
        }
    }

    private void Throw(Vector2 position, float groundY, float size, Color tint)
    {
        int index = FindIdle();
        Crumb crumb = _crumbs[index];
        crumb.Age = 0f;
        crumb.GroundY = groundY + Random.Range(-0.15f, 0.15f);
        crumb.Velocity = new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(0.8f, 2.6f));
        crumb.Renderer.sprite = _sprites[Random.Range(0, _sprites.Length)];
        crumb.Renderer.transform.position = position;
        float scale = size * Random.Range(0.6f, 1.3f) / crumb.Renderer.sprite.bounds.size.x;
        crumb.Renderer.transform.localScale = new Vector3(scale, scale, 1f);
        crumb.Color = tint;
        crumb.Renderer.color = tint;
        crumb.Renderer.sortingOrder = FlyingOrder;
        crumb.Renderer.enabled = true;
        _crumbs[index] = crumb;
    }

    private int FindIdle()
    {
        for (int i = 0; i < _crumbs.Count; i++)
        {
            if (!_crumbs[i].Renderer.enabled)
            {
                return i;
            }
        }

        SpriteRenderer renderer = new GameObject("Crumb").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform);
        renderer.enabled = false;
        _crumbs.Add(new Crumb { Renderer = renderer });

        return _crumbs.Count - 1;
    }

    private void Advance(int index, float deltaSeconds)
    {
        Crumb crumb = _crumbs[index];

        if (!crumb.Renderer.enabled)
        {
            return;
        }

        crumb.Age += deltaSeconds;
        crumb.Velocity.y -= Gravity * deltaSeconds;
        Vector2 position = (Vector2)crumb.Renderer.transform.position + (crumb.Velocity * deltaSeconds);

        if (position.y <= crumb.GroundY && crumb.Velocity.y < 0f)
        {
            position.y = crumb.GroundY;
            crumb.Velocity = Vector2.zero;
            // 바닥에 떨어진 부스러기는 개미 위에 얹혀 보이지 않게 뒤에 둔다.
            crumb.Renderer.sortingOrder = -Mathf.RoundToInt(crumb.GroundY * OrderPerUnit) - LandedOrderDrop;
        }

        crumb.Renderer.transform.position = position;
        Color color = crumb.Color;
        color.a = Mathf.Clamp01((LifeSeconds - crumb.Age) / FadeSeconds);
        crumb.Renderer.color = color;
        crumb.Renderer.enabled = crumb.Age < LifeSeconds;
        _crumbs[index] = crumb;
    }
}
