using UnityEngine;
using UnityEngine.UI;

// 색이 바뀌지 않는 글이나 그림 하나를 색표의 색으로 칠한다.
[RequireComponent(typeof(Graphic))]
public class PaletteTint : MonoBehaviour
{
    [SerializeField] private UiPalette _palette;
    [SerializeField] private UiColor _color;

    private void Awake()
    {
        GetComponent<Graphic>().color = _palette.Find(_color);
    }
}
