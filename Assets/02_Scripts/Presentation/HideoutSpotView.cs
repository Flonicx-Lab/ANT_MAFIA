using UnityEngine;

// 아지트의 자리 하나를 흐린 윤곽으로 두었다가, 채워질 때 커졌다 앉히고 흙먼지를 일으킨다.
public class HideoutSpotView : MonoBehaviour
{
    private const float PopSeconds = 0.4f;
    private const float PopRatio = 0.22f;
    private const float DustStartSize = 0.45f;
    private const float OutlineShadowAlpha = 0.35f;
    private static readonly Color s_outlineColor = new(0.42f, 0.2f, 0.15f, 0.5f);

    [SerializeField] private SpriteRenderer[] _parts;
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private SpriteRenderer _dust;

    private Vector3 _dustScale;
    private float _age = PopSeconds;

    public bool IsFilled { get; private set; }

    private void Awake()
    {
        _dustScale = _dust.transform.localScale;
    }

    private void Update()
    {
        if (_age >= PopSeconds)
        {
            return;
        }

        _age += Time.deltaTime;
        ShowPop(Mathf.Clamp01(_age / PopSeconds));
    }

    // 이어 연 판은 연출 없이 채워 둔다.
    public void Begin(bool isFilled)
    {
        _age = PopSeconds;
        Paint(isFilled);
        ShowPop(1f);
    }

    // 한 번 채워진 자리는 비지 않는다.
    public void Follow(bool shouldFill)
    {
        if (IsFilled || !shouldFill)
        {
            return;
        }

        _age = 0f;
        Paint(true);
    }

    private void Paint(bool isFilled)
    {
        IsFilled = isFilled;
        _shadow.color = new Color(1f, 1f, 1f, isFilled ? 1f : OutlineShadowAlpha);

        foreach (SpriteRenderer part in _parts)
        {
            part.color = isFilled ? Color.white : s_outlineColor;
        }
    }

    // 원점이 밑면이라 커져도 바닥에서 뜨지 않는다.
    private void ShowPop(float progress)
    {
        float swell = PopRatio * Mathf.Sin(progress * Mathf.PI) * (1f - (progress * 0.5f));
        transform.localScale = new Vector3(1f + swell, 1f + swell, 1f);
        _dust.enabled = progress < 1f;
        _dust.color = new Color(1f, 1f, 1f, 1f - (progress * progress));
        _dust.transform.localScale = _dustScale * Mathf.Lerp(DustStartSize, 1f, Mathf.Sqrt(progress));
    }
}
