using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 단추를 누르는 순간을 알리고, 누른 채 단추 위에 있는 동안을 알려 준다.
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float UnavailableContentAlpha = 0.6f;

    [SerializeField] private Button _button;
    [SerializeField] private CanvasGroup _contentGroup;

    public event Action Pressed;

    public bool IsHeld { get; private set; }

    private void OnDisable()
    {
        IsHeld = false;
    }

    // 누른 채 창을 벗어나면 떼는 알림이 오지 않을 수 있다.
    private void OnApplicationFocus(bool hasFocus)
    {
        IsHeld &= hasFocus;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !_button.interactable)
        {
            return;
        }

        IsHeld = true;
        Pressed?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        IsHeld = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsHeld = false;
    }

    public void SetAvailable(bool isAvailable)
    {
        _button.interactable = isAvailable;
        _contentGroup.alpha = isAvailable ? 1f : UnavailableContentAlpha;
    }
}
