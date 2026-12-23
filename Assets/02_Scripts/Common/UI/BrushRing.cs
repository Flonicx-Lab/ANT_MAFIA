using UnityEngine;

// 붓 자국으로 그린 원이나 선 하나를 자리와 굵기, 색에 맞춰 보여 준다.
public class BrushRing
{
    private const int Segments = 64;
    private const float StrokeGrain = 0.09f;
    private const int Order = 800; // 장물과 개미보다 앞이다
    private const string LayerName = "TransparentFX"; // 화면 효과 뒤에 그려 원의 색을 지키고, 신문에 실을 사진에는 찍히지 않는다

    private readonly LineRenderer _line;

    public BrushRing(string name, Transform parent, Material material)
    {
        _line = new GameObject(name).AddComponent<LineRenderer>();
        _line.transform.SetParent(parent, false);
        _line.gameObject.layer = LayerMask.NameToLayer(LayerName);
        _line.sharedMaterial = material;
        _line.useWorldSpace = true;
        _line.sortingOrder = Order;
        _line.enabled = false;
    }

    public void Hide() => _line.enabled = false;

    public void DrawCircle(Vector2 center, float radius, float width, Color color)
    {
        Prepare(Segments, true, width, color);

        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            _line.SetPosition(i, center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius));
        }
    }

    // 짧은 획은 결을 그만큼 덜 되풀이해야 잘게 부서지지 않는다. 끝은 붓을 뗀 듯 가늘다.
    public void DrawStroke(Vector2 from, Vector2 to, float width, Color color)
    {
        Prepare(2, false, width, color);
        _line.SetPosition(0, from);
        _line.SetPosition(1, to);
        _line.textureScale = new Vector2(StrokeGrain, 1f);
        _line.endWidth = 0f;
    }

    private void Prepare(int pointCount, bool isClosed, float width, Color color)
    {
        _line.enabled = true;
        _line.loop = isClosed;
        _line.positionCount = pointCount;
        _line.startWidth = width;
        _line.endWidth = width;
        _line.startColor = color;
        _line.endColor = color;
    }
}
