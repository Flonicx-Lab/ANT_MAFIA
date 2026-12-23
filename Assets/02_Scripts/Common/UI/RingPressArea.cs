using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 화면에 보이는 원 하나의 안쪽을 누르는 순간을 알린다. 원 안에서는 뒤의 값표와 물건이 눌리지 않는다.
public class RingPressArea : MonoBehaviour, ICanvasRaycastFilter, IPointerDownHandler
{
    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _canvas;

    private float _radiusPixels;

    public event Action Pressed;

    // center와 radius는 월드에서 잰다. 그리는 원의 바깥 끝까지 넘긴다.
    public void Show(Vector2 center, float radius)
    {
        Vector2 middle = _camera.WorldToScreenPoint(center);
        _radiusPixels = _camera.WorldToScreenPoint(center + (Vector2.right * radius)).x - middle.x;
        transform.position = middle;
        ((RectTransform)transform).sizeDelta = Vector2.one * (_radiusPixels * 2f / _canvas.scaleFactor);
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    // 네모난 자리의 귀퉁이는 뒤의 것이 받는다.
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        return Vector2.Distance(screenPoint, transform.position) <= _radiusPixels;
    }

    // 멈춘 동안의 누름은 받지 않는다.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Time.timeScale > 0f)
        {
            Pressed?.Invoke();
        }
    }
}
