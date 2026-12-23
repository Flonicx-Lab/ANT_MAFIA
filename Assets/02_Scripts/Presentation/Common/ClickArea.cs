using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 월드의 그림이나 화면의 단추를 누르는 순간을 알린다. 자식의 충돌 영역을 눌러도 여기로 올라온다.
public class ClickArea : MonoBehaviour, IPointerDownHandler
{
    private Collider2D _collider;

    public event Action Pressed;

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
    }

    // 충돌 영역이 자식이 아니라 자기에게 있을 때만 부른다.
    public bool Contains(Vector2 point) => _collider.OverlapPoint(point);

    // 마우스가 올라와 있다.
    public bool IsPointed(Camera camera)
    {
        Pointer pointer = Pointer.current;

        return pointer != null && Contains(camera.ScreenToWorldPoint(pointer.position.ReadValue()));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Pressed?.Invoke();
        }
    }
}
