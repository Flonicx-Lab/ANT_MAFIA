using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 이번 프레임에 마우스로 누른 장물을 찾는다.
public class LootMarkPointer : MonoBehaviour
{
    [SerializeField] private Camera _camera;

    // 상점처럼 화면 앞의 것을 눌렀거나 빈 땅을 눌렀으면 null이다. 겹친 장물은 앞에 보이는 것을 고른다.
    public LootBiteView FindPressed(IReadOnlyList<LootBiteView> views)
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !pointer.press.wasPressedThisFrame || EventSystem.current.IsPointerOverGameObject())
        {
            return null;
        }

        Vector2 point = _camera.ScreenToWorldPoint(pointer.position.ReadValue());
        LootBiteView pressed = null;

        for (int i = 0; i < views.Count; i++)
        {
            bool isInFront = pressed == null || views[i].ArtOrder > pressed.ArtOrder;

            if (isInFront && views[i].Contains(point))
            {
                pressed = views[i];
            }
        }

        return pressed;
    }
}
