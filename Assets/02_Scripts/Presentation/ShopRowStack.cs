using UnityEngine;

// 보이는 상점 줄만 위에서부터 빈틈없이 쌓고, 스크롤할 길이를 그만큼으로 맞춘다.
public class ShopRowStack : MonoBehaviour
{
    // 1080p에서 잰 16과 8이다. 화면의 기준은 720p라 1.5로 나눈다.
    private const float RowGap = 16f / 1.5f;
    private const float SubRowGap = 8f / 1.5f; // 들여 쓴 줄은 윗줄에 딸려 가까이 붙는다
    private const float SubRowIndent = 16f / 1.5f;

    [SerializeField] private RectTransform _reservedRow; // 꺼져 있어도 자리를 비워 두어, 나타날 때 다른 줄을 밀지 않는다

    public void Arrange()
    {
        float height = 0f;

        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf && child != _reservedRow)
            {
                continue;
            }

            var row = (RectTransform)child;
            float gap = row.anchoredPosition.x > SubRowIndent ? SubRowGap : RowGap;
            height += height > 0f ? gap : 0f;
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, -height);
            height += row.rect.height;
        }

        var group = (RectTransform)transform;
        group.sizeDelta = new Vector2(group.sizeDelta.x, height);
    }
}
