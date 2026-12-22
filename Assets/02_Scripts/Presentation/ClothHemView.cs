using System.Collections.Generic;
using UnityEngine;

// 단면선에서 늘어지는 식탁보 자락을 땅 그림의 천으로 이어 그린다. 멀어져도 땅의 천이 있는 폭을 따라간다.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ClothHemView : MonoBehaviour
{
    private const int Columns = 24;
    private const float HangPixels = 26f;
    private const float WavePixels = 7f;
    private const float ShadowPixels = 8f;
    private const float PixelsPerUnit = 72f;
    private static readonly int s_textureId = Shader.PropertyToID("_MainTex");
    private static readonly Color s_shade = new(0.18f, 0.14f, 0.2f);
    // 27번 그림에서 화면 배율마다 단면선이 지나는 높이와, 거기서 천이 시작하고 끝나는 가로 비율이다.
    private static readonly float[] s_lineRatios = { 0.847f, 0.88f, 0.918f, 0.957f, 0.994f };
    private static readonly float[] s_leftRatios = { 0.34f, 0.333f, 0.327f, 0.321f, 0.317f };
    private static readonly float[] s_rightRatios = { 0.422f, 0.417f, 0.415f, 0.416f, 0.417f };

    [SerializeField] private SpriteRenderer _ground;
    [SerializeField] private int _sortingOrder = -2800;

    private readonly List<Vector3> _vertices = new();
    private readonly List<Vector2> _uvs = new();
    private readonly List<Color> _colors = new();
    private readonly List<int> _triangles = new();
    private Mesh _mesh;

    private void OnDestroy()
    {
        Destroy(_mesh);
    }

    // lineY는 단면선의 월드 높이, shadeRatio는 잠긴 구간의 그늘이 진 정도(0~1)다.
    public void Show(float lineY, float zoom, float shadeRatio)
    {
        CreateMesh();
        _vertices.Clear();
        _uvs.Clear();
        _colors.Clear();
        _triangles.Clear();

        float unit = 1f / (PixelsPerUnit * zoom);
        AddStrip(lineY, unit, ShadowPixels, new Color(0f, 0f, 0f, 0.35f), new Color(0f, 0f, 0f, 0.35f));
        var tint = Color.Lerp(Color.white, s_shade, shadeRatio);
        AddStrip(lineY, unit, 0f, tint * new Color(0.95f, 0.95f, 0.95f), tint * new Color(0.68f, 0.66f, 0.7f));

        _mesh.Clear();
        _mesh.SetVertices(_vertices);
        _mesh.SetUVs(0, _uvs);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_triangles, 0);
    }

    private void AddStrip(float lineY, float unit, float dropPixels, Color top, Color bottom)
    {
        Bounds ground = _ground.bounds;
        float lineRatio = (ground.max.y - lineY) / ground.size.y;
        float leftRatio = FindRatio(s_leftRatios, lineRatio);
        float rightRatio = FindRatio(s_rightRatios, lineRatio);
        int first = _vertices.Count;

        for (int i = 0; i <= Columns; i++)
        {
            float across = i / (float)Columns;
            float u = Mathf.Lerp(leftRatio, rightRatio, across);
            float x = ground.min.x + (u * ground.size.x);
            // 양 끝은 천의 가장자리라 조금만 늘어지고, 가운데는 물결친다.
            float taper = Mathf.Clamp01(Mathf.Min(across, 1f - across) * 6f);
            float hang = (HangPixels + (Mathf.Sin(across * Mathf.PI * 5f) * WavePixels)) * Mathf.Lerp(0.3f, 1f, taper);
            float depth = (hang + dropPixels) * unit;
            // 땅 그림의 단면선 아래 무늬를 그대로 잇는다. 그림 끝을 넘으면 넘는 만큼 위에서 가져온다.
            float depthRatio = depth / ground.size.y;
            float topRatio = Mathf.Min(lineRatio, 1f - depthRatio);
            _vertices.Add(transform.InverseTransformPoint(new Vector3(x, lineY, 0f)));
            _vertices.Add(transform.InverseTransformPoint(new Vector3(x, lineY - depth, 0f)));
            _uvs.Add(new Vector2(u, 1f - topRatio));
            _uvs.Add(new Vector2(u, 1f - topRatio - depthRatio));
            _colors.Add(top);
            _colors.Add(bottom);
        }

        for (int i = 0; i < Columns; i++)
        {
            int left = first + (i * 2);
            _triangles.AddRange(new[] { left, left + 2, left + 1, left + 1, left + 2, left + 3 });
        }
    }

    private static float FindRatio(float[] ratios, float lineRatio)
    {
        for (int i = 1; i < s_lineRatios.Length; i++)
        {
            if (lineRatio <= s_lineRatios[i])
            {
                float between = Mathf.InverseLerp(s_lineRatios[i - 1], s_lineRatios[i], lineRatio);

                return Mathf.Lerp(ratios[i - 1], ratios[i], between);
            }
        }

        return ratios[^1];
    }

    private void CreateMesh()
    {
        if (_mesh != null)
        {
            return;
        }

        _mesh = new Mesh();
        GetComponent<MeshFilter>().sharedMesh = _mesh;
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.sortingOrder = _sortingOrder;
        var properties = new MaterialPropertyBlock();
        properties.SetTexture(s_textureId, _ground.sprite.texture);
        meshRenderer.SetPropertyBlock(properties);
    }
}
