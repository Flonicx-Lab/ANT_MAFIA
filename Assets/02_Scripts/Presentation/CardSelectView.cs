using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고를 카드가 떠 있는 동안 임시 버튼 세 개로 카드를 보여 주고 고른 카드를 전한다.
public class CardSelectView : MonoBehaviour
{
    private const int PercentScale = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 카드가 없을 때도 이벤트를 받는다
    [SerializeField] private Button[] _cardButtons;
    [SerializeField] private TMP_Text[] _cardLabels; // 버튼과 같은 순서

    private void OnEnable()
    {
        _director.CardOfferChanged += Refresh;

        for (int i = 0; i < _cardButtons.Length; i++)
        {
            int index = i;
            _cardButtons[i].onClick.AddListener(() => _director.PickCard(index));
        }
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _director.CardOfferChanged -= Refresh;

        foreach (Button button in _cardButtons)
        {
            button.onClick.RemoveAllListeners();
        }
    }

    private void Refresh()
    {
        bool isChoosing = _director.IsChoosingCard;
        _panel.SetActive(isChoosing);

        if (!isChoosing)
        {
            return;
        }

        for (int i = 0; i < _cardButtons.Length; i++)
        {
            bool hasCard = i < _director.PendingCards.Count;
            _cardButtons[i].gameObject.SetActive(hasCard);

            if (hasCard)
            {
                _cardLabels[i].text = Describe(_director.PendingCards[i]);
            }
        }
    }

    private static string Describe(Card card)
    {
        decimal percent = card.Rate * PercentScale;
        string grade = card.Grade switch
        {
            AntGrade.Common => "일반",
            AntGrade.Rare => "희귀",
            _ => "전설",
        };

        return card.Ability switch
        {
            CardAbility.BulkContract => $"단체 계약 [{grade}]\n조각 매입가 +{percent:0.##}%",
            CardAbility.Might => $"괴력 [{grade}]\n군단 근력 +{percent:0.##}%",
            _ => $"황금 짐 [{grade}]\n조각값 2배 확률 {percent:0.##}%",
        };
    }
}
