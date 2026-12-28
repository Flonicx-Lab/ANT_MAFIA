using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 가리킨 것의 설명 풍선을 그것의 바로 위나 옆에 띄우고, 다른 것을 가리킬 때까지 그 자리에 둔다.
public class TipBubbleView : MonoBehaviour
{
    private const float GapPixels = 10.67f; // 1080p에서 16픽셀이다
    private const float EdgePixels = 8f;
    private static readonly Vector3[] s_corners = new Vector3[4];

    [SerializeField] private RectTransform _bubble;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Side _side; // 위에 누르거나 읽을 것이 붙어 있으면 옆에 띄운다
    [SerializeField] private RectTransform _priceTags; // 옆에 띄운 풍선이 덮지 않을 값표의 묶음이다. 닿을 일이 없으면 비운다

    private readonly BubbleSpot _spot = new();

    private Component _target;
    private string _shownText;
    private Rect _area; // 가리킨 것이 차지한 화면 자리다

    private enum Side
    {
        Above,
        Left,
        Right
    }

    // 이름만 키워 적는다. 모든 풍선이 같은 모양이다.
    public static string Compose(string name, string description)
    {
        return $"<size=133%><b>{name}</b></size>\n{description}";
    }

    // 화면 UI가 차지한 화면 자리다.
    public static Rect FindArea(RectTransform rect)
    {
        rect.GetWorldCorners(s_corners);

        return Rect.MinMaxRect(s_corners[0].x, s_corners[0].y, s_corners[2].x, s_corners[2].y);
    }

    // 매 프레임 불러도 된다. text가 null이면 거둔다. target이 바뀔 때만 area 곁으로 옮긴다.
    public void Show(string text, Component target, Rect area)
    {
        if (text == null)
        {
            Hide();
            return;
        }

        // 상점의 목록은 구르고 값표도 움직이므로, 상점의 풍선은 매번 다시 놓아 값표를 비켜 간다.
        bool isFollowing = _priceTags != null;
        bool isWritten = _target == target && text == _shownText;

        if (_target != target || isFollowing)
        {
            _target = target;
            _area = area;
        }

        if (!isWritten)
        {
            Write(text);
        }

        if (!isWritten || isFollowing)
        {
            Place();
        }
    }

    public void Hide()
    {
        _target = null;
        _shownText = null;
        _bubble.gameObject.SetActive(false);
    }

    private void Write(string text)
    {
        _shownText = text;
        // 켜진 뒤에 써야 풍선의 크기를 바로 잴 수 있다.
        _bubble.gameObject.SetActive(true);
        _label.text = text;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
    }

    // 위가 모자라면 아래로 내리고, 화면을 넘치면 안쪽으로 민다.
    private void Place()
    {
        float scale = _bubble.lossyScale.x;
        Vector2 size = _bubble.rect.size * scale;
        float gap = GapPixels * scale;
        float edge = EdgePixels * scale;
        Vector2 corner = new(_area.center.x - (size.x * 0.5f), _area.yMax + gap);

        if (_side != Side.Above)
        {
            corner.x = _side == Side.Left ? _area.xMin - gap - size.x : _area.xMax + gap;
            corner.y = _area.center.y - (size.y * 0.5f);
        }
        else if (corner.y + size.y + edge > Screen.height)
        {
            corner.y = _area.yMin - gap - size.y;
        }

        corner.x = Mathf.Clamp(corner.x, edge, Screen.width - size.x - edge);
        corner.y = Mathf.Clamp(corner.y, edge, Screen.height - size.y - edge);

        if (_priceTags != null)
        {
            corner = AvoidPriceTags(new Rect(corner, size), gap);
        }

        _bubble.position = corner + Vector2.Scale(size, _bubble.pivot);
    }

    // 가리킨 것을 덮지 않게 그 옆줄을 따라 위아래로만 비켜선다.
    private Vector2 AvoidPriceTags(Rect home, float gap)
    {
        float edge = EdgePixels * _bubble.lossyScale.x;
        _spot.Reset();
        _spot.ClearAreas();
        _spot.KeepClear(_priceTags);

        return _spot.Find(home, Rect.MinMaxRect(home.xMin, edge, home.xMax, Screen.height - edge), gap).position;
    }
}
