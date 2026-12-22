using UnityEngine;
using UnityEngine.UI;

// 카드 그림을 종류의 모양과 기호로 감싼 표시다. 카드 화면과 가진 카드 칸이 같은 것을 쓴다.
public class CardMarkView : MonoBehaviour
{
    [SerializeField] private CardLookTable _looks;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private Image _edge;
    [SerializeField] private Image _paper;
    [SerializeField] private Image _art;
    [SerializeField] private Image _symbolBack;
    [SerializeField] private Image _symbol;

    public void Show(CardKind kind)
    {
        CardGroupLook look = _looks.FindGroup(kind);
        Color color = _palette.Find(CardGuide.FindGroup(kind));
        _edge.sprite = look.Shape;
        _edge.color = color;
        _paper.sprite = look.Shape;
        _paper.color = _palette.Find(UiColor.CardPaper);
        _art.sprite = _looks.FindArt(kind);
        _symbolBack.color = color;
        _symbol.sprite = look.Symbol;
        _symbol.color = _palette.Find(UiColor.CardPaper);
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
