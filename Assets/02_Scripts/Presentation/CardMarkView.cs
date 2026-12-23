using UnityEngine;
using UnityEngine.UI;

// 카드 한 장의 바탕색, 테두리, 그림이다. 카드 화면과 가진 카드 칸이 같은 것을 쓴다.
public class CardMarkView : MonoBehaviour
{
    [SerializeField] private CardLookTable _looks;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private Image _edge;
    [SerializeField] private Image _surface;
    [SerializeField] private Image _back;
    [SerializeField] private Image _art;

    public void Show(CardKind kind)
    {
        _edge.color = _palette.Find(CardGuide.IsEvolution(kind) ? UiColor.EvolutionEdge : UiColor.CardEdge);
        _surface.color = _palette.Find(CardGuide.IsActive(kind) ? UiColor.ActiveCard : UiColor.PassiveCard);
        _back.sprite = _looks.FindBack(kind);
        _back.color = _palette.Find(UiColor.CardPaper);
        _art.sprite = _looks.FindArt(kind);
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
