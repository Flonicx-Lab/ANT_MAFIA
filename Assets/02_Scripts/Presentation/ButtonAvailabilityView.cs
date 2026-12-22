using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 버튼을 누를 수 있는지에 따라 판 그림, 글자색, 아이콘 밝기를 바꿔 보여 준다.
public class ButtonAvailabilityView : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Graphic _icon; // 아이콘이 없는 버튼은 비운다
    [SerializeField] private Sprite _disabledPlate;
    [SerializeField] private Color _enabledTextColor = Color.white;
    [SerializeField] private Color _disabledTextColor = Color.gray;
    [SerializeField] private float _disabledIconAlpha = 0.5f;

    private bool _isShownAvailable;

    private void OnEnable()
    {
        Show(_button.IsInteractable());
    }

    // Button은 눌림 가능 여부가 바뀔 때 알려 주지 않으므로, 같은 프레임의 갱신이 끝난 뒤에 확인한다.
    private void LateUpdate()
    {
        bool isAvailable = _button.IsInteractable();

        if (isAvailable != _isShownAvailable)
        {
            Show(isAvailable);
        }
    }

    private void Show(bool isAvailable)
    {
        _isShownAvailable = isAvailable;
        _button.image.overrideSprite = isAvailable ? null : _disabledPlate;
        _label.color = isAvailable ? _enabledTextColor : _disabledTextColor;

        if (_icon == null)
        {
            return;
        }

        Color iconColor = _icon.color;
        iconColor.a = isAvailable ? 1f : _disabledIconAlpha;
        _icon.color = iconColor;
    }
}
