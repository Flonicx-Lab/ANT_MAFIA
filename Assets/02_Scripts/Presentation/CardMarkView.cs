using UnityEngine;
using UnityEngine.UI;

// 카드 한 장의 그림과 진화 테두리다. 카드 화면과 가진 카드 칸이 같은 것을 쓴다.
public class CardMarkView : MonoBehaviour
{
    [SerializeField] private CardLookTable _looks;
    [SerializeField] private Image _art;
    [SerializeField] private GameObject _evolutionFrame;

    public void Show(CardKind kind)
    {
        _art.sprite = _looks.FindArt(kind);
        _evolutionFrame.SetActive(CardGuide.IsEvolution(kind));
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
