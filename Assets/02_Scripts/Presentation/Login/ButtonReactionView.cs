using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 마우스가 올라온 단추는 커지고 글이 밝아지며 소리를 내고, 누르는 동안에는 작아진다. 잠긴 단추는 그대로 둔다.
public class ButtonReactionView : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private const float HoverScale = 1.06f; // 카드와 같다
    private const float PressedScale = 0.95f;

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private UiColor _hoverColor;

    private bool _isPointerOver;
    private bool _isPressed;
    private Color _restColor;

    // PaletteTint가 Awake에서 칠한 뒤라야 제 색이다.
    private void Start()
    {
        _restColor = _label.color;
    }

    // 누르는 중에 잠겨도 어긋난 크기나 색으로 남지 않게 매 프레임 맞춘다.
    private void LateUpdate()
    {
        bool isReacting = _isPointerOver && _button.IsInteractable();
        _isPressed &= isReacting;
        float scale = _isPressed ? PressedScale : HoverScale;
        transform.localScale = Vector3.one * (isReacting ? scale : 1f);
        _label.color = isReacting ? _palette.Find(_hoverColor) : _restColor;
    }

    private void OnDisable()
    {
        _isPointerOver = false;
        _isPressed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerOver = true;

        if (_button.IsInteractable())
        {
            SoundPlayer.Instance.Play(SoundCue.CardHover);
        }
    }

    public void OnPointerExit(PointerEventData eventData) => _isPointerOver = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPressed = eventData.button == PointerEventData.InputButton.Left && _button.IsInteractable();
    }

    public void OnPointerUp(PointerEventData eventData) => _isPressed = false;
}
