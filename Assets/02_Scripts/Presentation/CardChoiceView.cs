using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 카드 화면의 카드 한 장이다. 종류, 그림, 이름, 효과를 보이고 마우스가 올라오면 조금 커진다.
public class CardChoiceView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float HoverScale = 1.06f;

    [SerializeField] private CardLookTable _looks;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private Image _frame;
    [SerializeField] private CardMarkView _mark;
    [SerializeField] private TMP_Text _groupLabel;
    [SerializeField] private TMP_Text _timingLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _effectLabel;
    [SerializeField] private Button _button;

    public Button Button => _button;

    public void Show(CardKind kind)
    {
        CardGroup group = CardGuide.FindGroup(kind);
        _frame.sprite = _looks.FindGroup(kind).Frame;
        _frame.color = group == CardGroup.Instant ? _palette.Find(UiColor.InstantFrame) : Color.white;
        _mark.Show(kind);
        _groupLabel.text = CardGuide.FindName(group);
        _timingLabel.text = CardGuide.DescribeTiming(group);
        _nameLabel.text = CardGuide.FindName(kind);
        _effectLabel.text = CardGuide.Describe(kind);
        transform.localScale = Vector3.one;
        gameObject.SetActive(true);
    }

    public void OnPointerEnter(PointerEventData eventData) => transform.localScale = Vector3.one * HoverScale;

    public void OnPointerExit(PointerEventData eventData) => transform.localScale = Vector3.one;
}
