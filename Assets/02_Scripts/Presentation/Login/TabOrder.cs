using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 탭으로 정해 둔 순서의 칸과 단추를 옮겨 다니고, 지금 고른 것을 테로 보여 준다.
public class TabOrder : MonoBehaviour
{
    private const float FrameMargin = 16f; // 빛 테 그림의 바깥 번짐 폭과 같다

    [SerializeField] private Selectable[] _order;
    [SerializeField] private RectTransform _focusFrame; // 순서에 든 것과 부모가 같고 그 위에 겹쳐 그려져야 한다

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
        {
            SelectNext(keyboard.shiftKey.isPressed ? -1 : 1);
        }
    }

    private void LateUpdate()
    {
        int index = FindSelectedIndex();
        _focusFrame.gameObject.SetActive(index >= 0);

        if (index >= 0)
        {
            var item = (RectTransform)_order[index].transform;
            _focusFrame.anchoredPosition = item.anchoredPosition;
            _focusFrame.sizeDelta = item.sizeDelta + (Vector2.one * (FrameMargin * 2f));
        }
    }

    private int FindSelectedIndex()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        return Array.FindIndex(_order, item => item.gameObject == selected);
    }

    // 숨었거나 꺼진 것은 건너뛰고, 끝에서는 처음으로 돌아간다. 고른 것이 없으면 양 끝에서 시작한다.
    private void SelectNext(int step)
    {
        int index = FindSelectedIndex();

        if (index < 0 && step < 0)
        {
            index = 0;
        }

        for (int i = 0; i < _order.Length; i++)
        {
            index = (index + step + _order.Length) % _order.Length;

            if (_order[index].IsActive() && _order[index].IsInteractable())
            {
                _order[index].Select();
                return;
            }
        }
    }
}
