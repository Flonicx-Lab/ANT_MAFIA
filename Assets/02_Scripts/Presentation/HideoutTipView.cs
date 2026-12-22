using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 아지트에서 마우스가 가리킨 것의 설명 풍선을 그 위에 띄운다.
public class HideoutTipView : MonoBehaviour
{
    private const float GapPixels = 8f;

    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _bubble;
    [SerializeField] private TMP_Text _label;

    private string _shownText;

    // 이름만 키우고 금빛으로 적는다. 개미 풍선과 같은 모양이다.
    public static string Compose(string name, string description)
    {
        return $"<size=125%><color=#FFD65A>{name}</color></size>\n{description}";
    }

    public bool IsPointing(ClickArea area)
    {
        Pointer pointer = Pointer.current;

        return pointer != null
            && area.Contains(_camera.ScreenToWorldPoint(pointer.position.ReadValue()));
    }

    // text가 null이면 거둔다. top은 가리킨 것의 위 끝이다.
    public void Show(string text, Vector2 top)
    {
        _bubble.gameObject.SetActive(text != null);

        if (text == null)
        {
            _shownText = null;
            return;
        }

        if (text != _shownText)
        {
            _shownText = text;
            _label.text = text;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
        }

        Vector2 size = _bubble.rect.size * _canvas.scaleFactor;
        float gap = GapPixels * _canvas.scaleFactor;
        Vector2 point = _camera.WorldToScreenPoint(top);
        float left = Mathf.Clamp(point.x - (size.x * 0.5f), gap, Screen.width - size.x - gap);
        float bottom = Mathf.Clamp(point.y + gap, gap, Screen.height - size.y - gap);
        _bubble.position = new Vector2(left, bottom) + Vector2.Scale(size, _bubble.pivot);
    }
}
