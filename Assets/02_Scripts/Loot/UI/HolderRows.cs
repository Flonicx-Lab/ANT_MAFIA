using UnityEngine;

// 통째로 든 장물을 받치는 개미들이 앞뒤로 번갈아 서는 줄과 자리를 셈한다.
public readonly struct HolderRows
{
    private const float Gap = 0.5f;
    private const float Stagger = 0.22f;
    private const float FrontY = -0.1f;
    private const float BackY = 0.2f;
    private const float LayerGap = 0.16f;

    private readonly int _antCount;

    public int ColumnCount { get; }

    // 가장 앞줄 개미의 발 높이다.
    public float LowestY => FrontY - (_antCount > 0 ? FindLayer(_antCount - 1) * LayerGap : 0f);

    public HolderRows(float lootWidth, int antCount)
    {
        ColumnCount = Mathf.Max(2, Mathf.FloorToInt(lootWidth / Gap));
        _antCount = antCount;
    }

    public static bool IsFront(int index) => index % 2 == 0;

    public int FindLayer(int index) => index / 2 / ColumnCount;

    // 앞뒤로 번갈아 서고, 한 줄이 장물 폭을 채우면 바깥에 겹을 더한다.
    public Vector2 FindOffset(int index)
    {
        int layer = FindLayer(index);
        int sideCount = (_antCount + (IsFront(index) ? 1 : 0)) / 2;
        int rowCount = Mathf.Min(ColumnCount, sideCount - (layer * ColumnCount));
        float x = ((index / 2 % ColumnCount) - ((rowCount - 1) * 0.5f)) * Gap;
        float stagger = layer % 2 == 0 ? Stagger : 0f;

        return IsFront(index)
            ? new Vector2(x - stagger, FrontY - (layer * LayerGap))
            : new Vector2(x + stagger, BackY + (layer * LayerGap));
    }
}
