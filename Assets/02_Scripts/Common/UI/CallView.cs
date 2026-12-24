using TMPro;
using UnityEngine;

// 지금 누를 수 있는 것 하나를 글과 손 그림으로 가리킨다. 나타날 때 한 번만 움직인다.
public class CallView : MonoBehaviour
{
    private const int HandOrder = 1950;
    private const float TapSeconds = 0.35f;
    private const float TapHeight = 0.6f; // 손이 내려와 짚는 거리다
    private const float HandTop = 1.05f; // 손끝부터 손의 위 끝까지다
    private const float LabelGapPixels = 22f;
    private const float LabelMarginPixels = 12f;
    private const float PlayAreaRatio = 0.68f; // 상점 기둥이 덮지 않는 왼쪽 화면이다
    private const float PopSeconds = 0.18f;
    private const float PopRatio = 0.5f;

    [SerializeField] private Camera _camera;
    [SerializeField] private SpriteRenderer _hand;
    [SerializeField] private Vector2 _fingertipOffset; // 손끝이 닿을 때 그림의 가운데 자리다
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private bool _isLabelBelow; // 가리키는 것 위에 값표가 걸려 있을 때 켠다

    private float _homeSize;
    private float _handScale;
    private float _age;
    private bool _isShown;

    private void Awake()
    {
        _homeSize = _camera.orthographicSize;
        _handScale = _hand.transform.localScale.x;
        _hand.sortingOrder = HandOrder;
        Clear();
    }

    // 매 프레임 부른다. text가 null이면 글을 띄우지 않는다. 게임이 느려져도 신호는 제 빠르기로 뜬다.
    public void Show(Vector2 point, Vector2 radius, string text, bool hasHand)
    {
        _age = _isShown ? _age + Time.unscaledDeltaTime : 0f;
        _isShown = true;
        ShowHand(point, _camera.orthographicSize / _homeSize, hasHand);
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
    }

    // 위에서 내려와 한 번 짚고 멈춘다.
    private void ShowHand(Vector2 point, float viewRatio, bool hasHand)
    {
        _hand.enabled = hasHand;
        float raised = 1f - Mathf.Clamp01(_age / TapSeconds);
        _hand.transform.position = point + ((_fingertipOffset + new Vector2(0f, raised * raised * TapHeight)) * viewRatio);
        _hand.transform.localScale = Vector3.one * (_handScale * viewRatio);
    }

    // 가리키는 것과 손 그림 위에 적고, 화면에 자리가 없으면 아래에 적는다.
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
        float above = _camera.WorldToScreenPoint(point + (Vector2.up * Mathf.Max(radius.y, handTop))).y + gap;
        bool isBelow = _isLabelBelow || above + half.y + margin > Screen.height;
        float pop = 1f + (PopRatio * (1f - Mathf.Clamp01(_age / PopSeconds)));
        float halfWidth = half.x * pop; // 튀어나오는 동안에도 화면 끝에서 잘리지 않는다
        float right = (Screen.width * PlayAreaRatio) - halfWidth - margin;
        float x = Mathf.Clamp(_camera.WorldToScreenPoint(point).x, halfWidth + margin, right);
        _label.transform.position = new Vector2(x, isBelow ? below : above);
        _label.transform.localScale = Vector3.one * pop;
    }
}
