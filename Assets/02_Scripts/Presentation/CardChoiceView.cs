using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 카드 화면의 카드 한 장이다. 그림, 이름, 효과를 보이고 마우스가 올라오면 조금 커진다.
public class CardChoiceView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float HoverScale = 1.06f;

    [SerializeField] private Image _frame;
    [SerializeField] private Image _art;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _effectLabel;
    [SerializeField] private Button _button;

    public Button Button => _button;

    public void Show(CardKind kind, Sprite frame, Sprite art, Color tint)
    {
        _frame.sprite = frame;
        _frame.color = tint;
        _art.sprite = art;
        _art.enabled = art != null;
        _nameLabel.text = CardGuide.FindName(kind);
        _effectLabel.text = CardGuide.Describe(kind);
        transform.localScale = Vector3.one;
        gameObject.SetActive(true);
    }

    public void OnPointerEnter(PointerEventData eventData) => transform.localScale = Vector3.one * HoverScale;

    public void OnPointerExit(PointerEventData eventData) => transform.localScale = Vector3.one;
}
