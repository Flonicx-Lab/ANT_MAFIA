using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 카드 화면의 카드 한 장이다. 그림, 이름, 효과와 가진 진화 재료를 보이고 마우스가 올라오면 조금 커진다.
public class CardChoiceView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float HoverScale = 1.06f;

    [SerializeField] private CardLookTable _looks;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private CardMarkView _mark;
    [SerializeField] private GameObject _corners; // 진화 카드에만 있는 모서리 장식이다
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _effectLabel;
    [SerializeField] private GameObject _mateNote;
    [SerializeField] private Image _mateArt;
    [SerializeField] private Button _button;

    public Button Button => _button;

    // ownedMate는 고르면 진화가 이어지는, 이미 가진 짝이다. 없으면 null이다.
    public void Show(CardKind kind, CardKind? ownedMate)
    {
        _mark.Show(kind);
        _corners.SetActive(CardGuide.IsEvolution(kind));
        _nameLabel.text = CardGuide.FindName(kind);
        _effectLabel.text = CardGuide.Describe(kind, _palette.Find(UiColor.CardNumber));
        _mateNote.SetActive(ownedMate.HasValue);

        if (ownedMate.HasValue)
        {
            _mateArt.sprite = _looks.FindArt(ownedMate.Value);
        }

        transform.localScale = Vector3.one;
        gameObject.SetActive(true);
    }

    public void OnPointerEnter(PointerEventData eventData) => transform.localScale = Vector3.one * HoverScale;

    public void OnPointerExit(PointerEventData eventData) => transform.localScale = Vector3.one;
}
