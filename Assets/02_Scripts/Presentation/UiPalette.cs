using UnityEngine;

// 상점, 카드, 로그인 화면의 색을 한곳에 모은 색표다.
[CreateAssetMenu(menuName = "ANT MAFIA/UI Palette")]
public class UiPalette : ScriptableObject
{
    [Header("상점과 로그인")]
    [SerializeField] private Color _panelBack;
    [SerializeField] private Color _paperText;
    [SerializeField] private Color _lightText;
    [SerializeField] private Color _lockedText;
    [SerializeField] private Color _hintText;
    [SerializeField] private Color _debtText;
    [SerializeField] private Color _affordable;
    [SerializeField] private Color _expensive;
    [SerializeField] private Color _inputBack;
    [SerializeField] private Color _selectedText; // 금색으로 칠한 고른 묶음 위의 글이다
    [SerializeField] private Color _screenTint; // 로그인과 결산의 바탕 그림에 곱한다

    [Header("카드")]
    [SerializeField] private Color _cardDim;
    [SerializeField] private Color _cardTitle;
    [SerializeField] private Color _cardText;
    [SerializeField] private Color _cardPaper;
    [SerializeField] private Color _instantFrame; // 갈색 앞면에 곱해 붉게 물들인다
    [SerializeField] private Color _skillCard;
    [SerializeField] private Color _pairCard;
    [SerializeField] private Color _evolutionCard;
    [SerializeField] private Color _instantCard;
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
            UiColor.InstantFrame => _instantFrame,
            UiColor.SkillCard => _skillCard,
            UiColor.PairCard => _pairCard,
            UiColor.EvolutionCard => _evolutionCard,
            UiColor.InstantCard => _instantCard,
            UiColor.CardBarBack => _cardBarBack,
            UiColor.CardBarFill => _cardBarFill,
            UiColor.SelectedText => _selectedText,
            UiColor.ScreenTint => _screenTint,
            _ => throw new System.ArgumentOutOfRangeException(nameof(color), color, null)
        };
    }

    public Color Find(CardGroup group) => Find(UiColor.SkillCard + (int)group);
}
