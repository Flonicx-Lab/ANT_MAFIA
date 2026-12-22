using UnityEngine;
using UnityEngine.EventSystems;

// 마우스를 올린 동안 UI 요소를 조금 키운다.
public class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float _hoverScale = 1.05f;

    private void OnDisable()
    {
        // 고른 카드는 벗어남 알림 없이 꺼지므로 여기서 되돌린다.
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.localScale = Vector3.one * _hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = Vector3.one;
    }
}
