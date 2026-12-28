using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 휠을 굴린 칸만큼 스크롤 목록이 미끄러지다 서게 한다.
public class WheelGlide : MonoBehaviour, IScrollHandler
{
    [SerializeField] private ScrollRect _scroll; // 제 휠 감도를 0으로 두어야 두 번 움직이지 않는다
    [SerializeField] private float _tickLength = 70f; // 휠 한 칸에 가는 길이다

    public void OnScroll(PointerEventData eventData)
    {
        float ticks = -eventData.currentInputModule.ConvertPointerEventScrollDeltaToTicks(eventData.scrollDelta).y;

        // 속도가 1초마다 감속 비율만큼 남으므로, 이 빠르기로 떠나면 정한 길이에서 선다.
        float speed = ticks * _tickLength * -Mathf.Log(_scroll.decelerationRate);
        bool isTurning = speed * _scroll.velocity.y < 0f;
        _scroll.velocity = new Vector2(0f, isTurning ? speed : _scroll.velocity.y + speed);
    }
}
