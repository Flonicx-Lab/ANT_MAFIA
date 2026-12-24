using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 끌지 않고 눌렀다 뗀 것과 가만히 누르고 있는 동안을 알리고, 꺼진 단추를 누르면 거절한다.
public class HoldButton : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
    private const float HoldSeconds = 0.25f;

    [SerializeField] private Button _button;

    private bool _isPointerDown;
    private bool _wasHeld;
    private float _downSeconds;

    // 진열대를 끌어 움직이는 손이 물건을 사지 않게, 누르는 순간에는 알리지 않는다.
    public event Action Pressed;

    public bool IsHeld { get; private set; }

    private void Update()
    {
        if (!_isPointerDown || IsHeld)
        {
            return;
        }

        _downSeconds += Time.deltaTime;

        if (_downSeconds >= HoldSeconds && _button.interactable)
        {
            IsHeld = true;
            _wasHeld = true;
            Pressed?.Invoke();
        }
    }

    private void OnDisable()
    {
        Release();
    }

    // 누른 채 창을 벗어나면 떼는 알림이 오지 않을 수 있다.
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            Release();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _isPointerDown = _button.interactable;
        _wasHeld = false;
        _downSeconds = 0f;
    }

    // 끌기 시작하면 이벤트 시스템이 손을 떼기 전에도 부르고, 그 누름은 클릭으로 치지 않는다.
    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Release();
    }

    // 누르고 있는 동안 이미 알린 것은 뗄 때 다시 알리지 않는다.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || _wasHeld)
        {
            return;
        }

        if (!_button.interactable)
        {
            SoundPlayer.Instance.PlayRefusal();
            return;
        }

        Pressed?.Invoke();
    }

    public void SetAvailable(bool isAvailable)
    {
        _button.interactable = isAvailable;
    }

    private void Release()
    {
        _isPointerDown = false;
        IsHeld = false;
    }
}
