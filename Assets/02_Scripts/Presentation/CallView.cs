using TMPro;
using UnityEngine;

// 지금 누를 수 있는 것 하나를 붉은 고리와 글, 손 그림으로 가리킨다. 장물, 상자, 구멍이 같은 모습을 쓴다.
public class CallView : MonoBehaviour
{
    private const int RingSegments = 64;
    private const int RippleCount = 2;
    private const float RippleSeconds = 1.1f;
    private const float RippleGrowth = 0.45f;
    private const float RippleGap = 0.35f; // 작은 것을 가리켜도 퍼지는 폭이 보이게 한다
    private const float RippleWidth = 0.13f;
    private const float RimRatio = 1.9f; // 붉은 천 위에서도 보이게 두르는 밝은 테의 굵기 비율이다
    private const int RingOrder = 780; // 박자의 원보다 뒤, 장물보다 앞이다
    private const int HandOrder = 1950;
    private const float TapSpeed = 6f;
    private const float TapHeight = 0.28f;
    private const float HandTop = 1.05f; // 손끝부터 가장 높이 든 손의 위 끝까지다
    private const float LabelGapPixels = 22f;
    private const float LabelMarginPixels = 12f;
    private const float PlayAreaRatio = 0.7375f; // 상점이 덮지 않는 왼쪽 화면이다
    private const float PopSeconds = 0.18f;
    private const float PopRatio = 0.5f;

    [SerializeField] private Camera _camera;
    [SerializeField] private Material _ringMaterial;
    [SerializeField] private SpriteRenderer _hand;
    [SerializeField] private Vector2 _fingertipOffset; // 손끝이 닿을 때 그림의 가운데 자리다
    [SerializeField] private bool _isOnButton; // 화면 단추는 손 그림을 가리므로 손끝을 고리의 위 끝에 댄다
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private Color _ringColor = new(1f, 0.16f, 0.12f);
    [SerializeField] private Color _rimColor = new(1f, 0.93f, 0.8f);

    private LineRenderer[] _ripples;
    private LineRenderer[] _rims;
    private float _homeSize;
    private float _handScale;
    private float _age;
    private bool _isShown;

    private void Awake()
    {
        _homeSize = _camera.orthographicSize;
        _handScale = _hand.transform.localScale.x;
        _ripples = new LineRenderer[RippleCount];
        _rims = new LineRenderer[RippleCount];

        for (int i = 0; i < RippleCount; i++)
        {
            _rims[i] = CreateRing(RingOrder);
            _ripples[i] = CreateRing(RingOrder + 1);
        }

        _hand.sortingOrder = HandOrder;
        Clear();
    }

    // 매 프레임 부른다. text가 null이면 글을 띄우지 않는다. 게임이 느려져도 신호는 제 빠르기로 뛴다.
    public void Show(Vector2 point, Vector2 radius, string text, bool hasHand)
    {
        _age = _isShown ? _age + Time.unscaledDeltaTime : 0f;
        _isShown = true;
        float viewRatio = _camera.orthographicSize / _homeSize;

        for (int i = 0; i < RippleCount; i++)
        {
            ShowRipple(i, point, radius, viewRatio);
        }

        ShowHand(_isOnButton ? point + (Vector2.up * radius.y) : point, viewRatio, hasHand);
        ShowLabel(point, radius, text);
    }

    public void Hide()
    {
        if (_isShown)
        {
            Clear();
        }
    }

    private void Clear()
    {
        _isShown = false;
        _hand.enabled = false;
        _label.enabled = false;
        System.Array.ForEach(_ripples, ring => ring.enabled = false);
        System.Array.ForEach(_rims, ring => ring.enabled = false);
    }

    private void ShowRipple(int index, Vector2 point, Vector2 radius, float viewRatio)
    {
        float progress = Mathf.Repeat((_age / RippleSeconds) + ((float)index / RippleCount), 1f);
        Vector2 spread = radius + ((radius * RippleGrowth) + (Vector2.one * (RippleGap * viewRatio))) * progress;
        float strength = 1f - (progress * progress);
        float width = RippleWidth * viewRatio * Mathf.Lerp(1f, 0.5f, progress);
        DrawRing(_rims[index], point, spread, width * RimRatio, _rimColor, strength * 0.7f);
        DrawRing(_ripples[index], point, spread, width, _ringColor, strength);
    }

    private void ShowHand(Vector2 point, float viewRatio, bool hasHand)
    {
        _hand.enabled = hasHand;
        float tap = Mathf.Abs(Mathf.Sin(_age * TapSpeed * 0.5f)) * TapHeight;
        _hand.transform.position = point + ((_fingertipOffset + new Vector2(0f, tap)) * viewRatio);
        _hand.transform.localScale = Vector3.one * (_handScale * viewRatio);
    }

    // 고리와 손 그림 위에 적고, 화면에 자리가 없으면 아래에 적는다.
    private void ShowLabel(Vector2 point, Vector2 radius, string text)
    {
        _label.enabled = text != null;

        if (text == null)
        {
            return;
        }

        _label.text = text;
        float scale = _canvas.scaleFactor;
        Vector2 half = new Vector2(_label.preferredWidth, _label.preferredHeight) * (0.5f * scale);
        float margin = LabelMarginPixels * scale;
        float gap = (LabelGapPixels * scale) + half.y;
        float below = _camera.WorldToScreenPoint(point + (Vector2.down * radius.y)).y - gap;
        float handTop = _hand.enabled ? HandTop * _camera.orthographicSize / _homeSize : 0f;
        handTop += _isOnButton ? radius.y : 0f;
        float above = _camera.WorldToScreenPoint(point + (Vector2.up * Mathf.Max(radius.y, handTop))).y + gap;
        bool isBelow = above + half.y + margin > Screen.height;
        float right = (Screen.width * PlayAreaRatio) - half.x - margin;
        float x = Mathf.Clamp(_camera.WorldToScreenPoint(point).x, half.x + margin, right);
        float pop = 1f + (PopRatio * (1f - Mathf.Clamp01(_age / PopSeconds)));
        _label.transform.position = new Vector2(x, isBelow ? below : above);
        _label.transform.localScale = Vector3.one * pop;
    }

    private LineRenderer CreateRing(int order)
    {
        LineRenderer ring = new GameObject("CallRing").AddComponent<LineRenderer>();
        ring.transform.SetParent(transform, false);
        ring.sharedMaterial = _ringMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = RingSegments;
        ring.sortingOrder = order;

        return ring;
    }

    private static void DrawRing(
        LineRenderer ring, Vector2 center, Vector2 radius, float width, Color color, float strength)
    {
        color.a = strength;
        ring.enabled = true;
        ring.startColor = color;
        ring.endColor = color;
        ring.widthMultiplier = width;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            ring.SetPosition(i, center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius));
        }
    }
}
