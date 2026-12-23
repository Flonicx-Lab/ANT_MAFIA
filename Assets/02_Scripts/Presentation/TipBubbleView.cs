using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 가리킨 것의 설명 풍선을 마우스 바로 위에 띄우고, 다른 것을 가리킬 때까지 그 자리에 둔다.
public class TipBubbleView : MonoBehaviour
{
    private const float GapPixels = 10.67f; // 1080p에서 16픽셀이다
    private const float EdgePixels = 8f;
    private const float CursorPixels = 48f; // 커서는 해상도와 상관없이 같은 크기다

    [SerializeField] private RectTransform _bubble;
    [SerializeField] private TMP_Text _label;

    private Component _target;
    private string _shownText;
    private Vector2 _anchor; // 풍선을 처음 띄울 때의 마우스 자리다

    // 이름만 키우고 금빛으로 적는다. 모든 풍선이 같은 모양이다.
    public static string Compose(string name, string description)
    {
        return $"<size=125%><color=#FFD65A>{name}</color></size>\n{description}";
    }

    // 매 프레임 불러도 된다. text가 null이면 거둔다. target이 바뀔 때만 마우스 위로 옮긴다.
    public void Show(string text, Component target)
    {
        if (text == null || Pointer.current == null)
        {
            Hide();
            return;
        }

        bool isMoved = _target != target;

        if (!isMoved && text == _shownText)
        {
            return;
        }

        if (isMoved)
        {
            _target = target;
            _anchor = Pointer.current.position.ReadValue();
        }

        _shownText = text;
        // 켜진 뒤에 써야 풍선의 크기를 바로 잴 수 있다.
        _bubble.gameObject.SetActive(true);
        _label.text = text;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
        Place();
    }

    public void Hide()
    {
        _target = null;
        _shownText = null;
        _bubble.gameObject.SetActive(false);
    }

    // 위가 모자라면 커서 아래로 내리고, 옆으로 넘치면 안쪽으로 민다.
    private void Place()
    {
        float scale = _bubble.lossyScale.x;
        Vector2 size = _bubble.rect.size * scale;
        float gap = GapPixels * scale;
        float edge = EdgePixels * scale;
        bool isBelow = _anchor.y + gap + size.y + edge > Screen.height;
        float bottom = isBelow ? _anchor.y - CursorPixels - gap - size.y : _anchor.y + gap;
        float left = Mathf.Clamp(_anchor.x - (size.x * 0.5f), edge, Screen.width - size.x - edge);
        _bubble.position = new Vector2(left, bottom) + Vector2.Scale(size, _bubble.pivot);
    }
}
