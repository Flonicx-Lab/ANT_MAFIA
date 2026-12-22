using UnityEngine;

// 잠긴 구간을 덮는 어두운 덮개다. 가장자리가 부드럽게 번지고, 열 때는 경계에서부터 빛이 번지며 걷힌다.
public class FogCover : MonoBehaviour
{
    private const int Width = 256;
    private const int Height = 128;
    private const float Feather = 1.1f;
    private const float GlowWidth = 1.2f;
    private const float GlowAlpha = 0.45f;
    private static readonly Color s_dark = new(0.04f, 0.02f, 0.07f, 0.86f);
    private static readonly Color s_glow = new(1f, 0.86f, 0.55f);
    private static readonly int s_fogColorId = Shader.PropertyToID("_FogColor");
    private static readonly int s_fogAreaId = Shader.PropertyToID("_FogArea");

    [SerializeField] private SpriteRenderer _art; // 땅과 같은 크기로 놓는다
    [SerializeField] private float _worldWidth = 33.333f;
    [SerializeField] private float _worldHeight = 16.667f;
    [SerializeField] private SpriteRenderer[] _fronts; // 땅의 앞면이다. 첫째는 윗변이 단면선에 닿는 나무다

    private readonly Color32[] _pixels = new Color32[Width * Height];
    private readonly float[] _fromEdges = new float[Height];
    private readonly float[] _toEdges = new float[Height];
    private readonly float[] _revealEdges = new float[Height];
    private float[] _shownEdges;
    private MaterialPropertyBlock _frontBlock;
    private Texture2D _texture;

    private float Left => transform.position.x - (_worldWidth * 0.5f);

    private float Bottom => transform.position.y - (_worldHeight * 0.5f);

    private void Awake()
    {
        _frontBlock = new MaterialPropertyBlock();
    }

    // 단면선이 지나는 땅의 높이는 화면 배율을 따라 바뀐다.
    private void LateUpdate()
    {
        if (_shownEdges != null)
        {
            ShadeFronts();
        }
    }

    private void OnDestroy()
    {
        if (_texture != null)
        {
            Destroy(_art.sprite);
            Destroy(_texture);
        }
    }

    // null이면 덮을 것이 없다.
    public void Cover(CrateRowView row)
    {
        FindEdges(row, _fromEdges);
        Paint(_fromEdges, 0f);
    }

    public void PrepareReveal(CrateRowView from, CrateRowView to)
    {
        FindEdges(from, _fromEdges);
        FindEdges(to, _toEdges);
    }

    // progress는 0에서 1이다.
    public void Reveal(float progress)
    {
        for (int y = 0; y < Height; y++)
        {
            _revealEdges[y] = Mathf.Lerp(_fromEdges[y], _toEdges[y], Mathf.SmoothStep(0f, 1f, progress));
        }

        Paint(_revealEdges, Mathf.Sin(progress * Mathf.PI) * GlowAlpha);
    }

    private void FindEdges(CrateRowView row, float[] edges)
    {
        for (int y = 0; y < Height; y++)
        {
            float worldY = Bottom + ((y + 0.5f) / Height * _worldHeight);
            edges[y] = row == null ? Left + _worldWidth + Feather : row.FindEdgeX(worldY);
        }
    }

    private void ShadeFronts()
    {
        Bounds front = _fronts[0].bounds;
        int row = Mathf.Clamp((int)((front.max.y - Bottom) / _worldHeight * Height), 0, Height - 1);
        var area = new Vector4(_shownEdges[row], Feather, front.max.y, front.size.y);

        foreach (SpriteRenderer renderer in _fronts)
        {
            renderer.GetPropertyBlock(_frontBlock);
            _frontBlock.SetColor(s_fogColorId, s_dark);
            _frontBlock.SetVector(s_fogAreaId, area);
            renderer.SetPropertyBlock(_frontBlock);
        }
    }

    private void Paint(float[] edges, float glowAlpha)
    {
        _shownEdges = edges;
        CreateTexture();

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float distance = Left + ((x + 0.5f) / Width * _worldWidth) - edges[y];
                float dark = Mathf.SmoothStep(0f, 1f, distance / Feather) * s_dark.a;
                float falloff = distance / GlowWidth;
                float glow = Mathf.Exp(-falloff * falloff) * glowAlpha * (1f - dark);
                float alpha = dark + glow;
                Color color = alpha > 0f ? Color.Lerp(s_dark, s_glow, glow / alpha) : s_dark;
                color.a = alpha;
                _pixels[(y * Width) + x] = color;
            }
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply();
    }

    private void CreateTexture()
    {
        if (_texture != null)
        {
            return;
        }

        _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var rect = new Rect(0f, 0f, Width, Height);
        _art.sprite = Sprite.Create(_texture, rect, Vector2.one * 0.5f, Width / _worldWidth);
    }
}
