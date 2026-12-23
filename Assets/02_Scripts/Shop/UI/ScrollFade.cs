using UnityEngine;
using UnityEngine.UI;

// 스크롤 목록에서 더 볼 것이 있는 쪽 끝만 옅어지게 한다.
public class ScrollFade : MonoBehaviour
{
    // 옅어지는 폭보다 빨리 드러나야 끝을 막 벗어난 줄이 자리 밖으로 비치지 않는다.
    private const float RevealSpeed = 3f;

    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectMask2D _mask; // 옅어지는 폭은 이 마스크의 부드러움이 정한다

    private void LateUpdate()
    {
        float top = _scroll.content.anchoredPosition.y;
        float bottom = _scroll.content.rect.height - _scroll.viewport.rect.height - top;
        _mask.padding = new Vector4(0f, FindPadding(bottom), 0f, FindPadding(top));
    }

    // 마스크의 부드러움은 양 끝에 함께 걸린다. 다 본 쪽은 마스크를 밖으로 넓혀 옅어지는 자리를 화면 밖에 둔다.
    private float FindPadding(float hiddenLength)
    {
        return Mathf.Min(0f, (Mathf.Max(0f, hiddenLength) * RevealSpeed) - _mask.softness.y);
    }
}
