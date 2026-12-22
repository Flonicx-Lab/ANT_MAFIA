using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 월드의 그림을 누르는 순간을 알린다. 자식의 충돌 영역을 눌러도 여기로 올라온다.
public class ClickArea : MonoBehaviour, IPointerDownHandler
{
    public event Action Pressed;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Pressed?.Invoke();
        }
    }
}
