using UnityEngine;

// 상점, 카드, 로그인 화면의 색을 한곳에 모은 색표다.
[CreateAssetMenu(menuName = "ANT MAFIA/UI Palette")]
public class UiPalette : ScriptableObject
{
    [Header("상점과 로그인")]
    [SerializeField] private Color _panelBack;
    [SerializeField] private Color _paperText;
    [SerializeField] private Color _lightText;
    [SerializeField] private Color _dimText; // 지금은 사지 못하는 줄과 고르지 않은 묶음의 글이다
    [SerializeField] private Color _lockedText;
    [SerializeField] private Color _hintText;
    [SerializeField] private Color _debtText;
    [SerializeField] private Color _affordable;
    [SerializeField] private Color _expensive;
    [SerializeField] private Color _inputBack;
    [SerializeField] private Color _selectedText; // 금색으로 칠한 고른 묶음 위의 글이다
    [SerializeField] private Color _screenTint; // 로그인과 결산의 바탕 그림에 곱한다

    [Header("불이 비친 종이 위의 글")]
    [SerializeField] private Color _paperInk;
    [SerializeField] private Color _paperMoney;

    [Header("카드")]
    [SerializeField] private Color _cardDim;
    [SerializeField] private Color _cardTitle;
    [SerializeField] private Color _cardText;
    [SerializeField] private Color _cardPaper;
    [SerializeField] private Color _cardNumber;
    [SerializeField] private Color _passiveCard;
    [SerializeField] private Color _cardEdge;
    [SerializeField] private Color _evolutionEdge;
    [SerializeField] private Color _activeCard;
    [SerializeField] private Color _cardBarBack;
    [SerializeField] private Color _cardBarFill;

    public Color Find(UiColor color)
    {
        return color switch
        {
            UiColor.PanelBack => _panelBack,
            UiColor.PaperText => _paperText,
            UiColor.LightText => _lightText,
            UiColor.LockedText => _lockedText,
            UiColor.HintText => _hintText,
            UiColor.DebtText => _debtText,
            UiColor.Affordable => _affordable,
            UiColor.Expensive => _expensive,
            UiColor.InputBack => _inputBack,
            UiColor.CardDim => _cardDim,
            UiColor.CardTitle => _cardTitle,
            UiColor.CardText => _cardText,
            UiColor.CardPaper => _cardPaper,
            UiColor.CardNumber => _cardNumber,
            UiColor.PassiveCard => _passiveCard,
            UiColor.CardEdge => _cardEdge,
            UiColor.EvolutionEdge => _evolutionEdge,
            UiColor.ActiveCard => _activeCard,
            UiColor.CardBarBack => _cardBarBack,
            UiColor.CardBarFill => _cardBarFill,
            UiColor.SelectedText => _selectedText,
            UiColor.ScreenTint => _screenTint,
            UiColor.PaperInk => _paperInk,
            UiColor.PaperMoney => _paperMoney,
            UiColor.DimText => _dimText,
            _ => throw new System.ArgumentOutOfRangeException(nameof(color), color, null)
        };
    }
}
