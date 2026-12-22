using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 월드의 그림을 누르는 순간을 알린다. 자식의 충돌 영역을 눌러도 여기로 올라온다.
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

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Pressed?.Invoke();
        }
    }
}
