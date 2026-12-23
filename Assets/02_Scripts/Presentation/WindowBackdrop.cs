using UnityEngine;

// 카드와 멈춤 창이 떠 있는 동안 뒤의 글, 단추, 안내 손가락을 끈다.
// 상점의 나무 선반은 제 CanvasGroup이 이 투명도를 따르지 않아 남는다. 함께 끄면 하늘 그림이 끝난 자리가 네모나게 비친다.
[DefaultExecutionOrder(100)] // 창을 여닫는 화면이 이번 프레임을 마친 뒤에 봐야 한 프레임도 비치지 않는다
public class WindowBackdrop : MonoBehaviour
{
    [SerializeField] private PauseMenu _pause;
    [SerializeField] private CardPanel _cardPanel;
    [SerializeField] private CanvasGroup[] _huds; // 창이 아닌 화면 UI와 멈춤 단추다
    [SerializeField] private CanvasGroup _cardGroup; // 카드를 고르다 멈추면 카드도 뒤의 글이다
    [SerializeField] private Renderer[] _worldHints; // 놀이판에 바로 그린 글과 안내 손가락이다

    private void LateUpdate()
    {
        bool isCovered = _pause.IsOpen || _cardPanel.gameObject.activeSelf;
        _cardGroup.alpha = _pause.IsOpen ? 0f : 1f;

        foreach (CanvasGroup hud in _huds)
        {
            hud.alpha = isCovered ? 0f : 1f;
            hud.blocksRaycasts = !isCovered;
        }

        foreach (Renderer worldHint in _worldHints)
        {
            worldHint.enabled = !isCovered;
        }
    }
}
