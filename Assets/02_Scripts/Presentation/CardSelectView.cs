using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고를 카드가 떠 있는 동안 카드 세 장을 등급 판과 능력 그림으로 보여 주고 고른 카드를 전한다.
public class CardSelectView : MonoBehaviour
{
    private const int PercentScale = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 카드가 없을 때도 이벤트를 받는다
    [SerializeField] private Button[] _cardButtons;
    [SerializeField] private TMP_Text[] _titleLabels; // 아래 배열까지 모두 버튼과 같은 순서
    [SerializeField] private TMP_Text[] _cardLabels;
    [SerializeField] private Image[] _cardIcons;
    [SerializeField] private GameObject[] _doubleMarks; // 황금 짐의 「2배」 표식
    [SerializeField] private Sprite[] _gradePlates; // 일반, 희귀, 전설 순서
    [SerializeField] private Color[] _gradeColors; // 일반, 희귀, 전설 순서
    [SerializeField] private Sprite[] _abilityIcons; // CardAbility 순서에서 None을 뺀 것
    [SerializeField] private Color _goldenColor = Color.yellow;
    [SerializeField] private float _goldenIconScale = 1.8f; // 설탕 조각 원화는 여백이 넓어 키워 보인다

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
                Show(i, _director.PendingCards[i]);
            }
        }
    }

    private void Show(int index, Card card)
    {
        bool isGolden = card.Ability == CardAbility.GoldenLoad;

        _cardButtons[index].image.sprite = _gradePlates[(int)card.Grade];
        _titleLabels[index].text = DescribeTitle(card);
        _titleLabels[index].color = _gradeColors[(int)card.Grade];
        _cardLabels[index].text = DescribeEffect(card);
        _cardIcons[index].sprite = _abilityIcons[(int)card.Ability - 1];
        _cardIcons[index].color = isGolden ? _goldenColor : Color.white;
        _cardIcons[index].rectTransform.localScale = Vector3.one * (isGolden ? _goldenIconScale : 1f);
        _doubleMarks[index].SetActive(isGolden);
    }

    private static string DescribeTitle(Card card)
    {
        string grade = card.Grade switch
        {
            AntGrade.Common => "일반",
            AntGrade.Rare => "희귀",
            _ => "전설",
        };
        string abilityName = card.Ability switch
        {
            CardAbility.BulkContract => "단체 계약",
            CardAbility.Might => "괴력",
            _ => "황금 짐",
        };

        return $"<size=70%>{grade}</size>\n{abilityName}";
    }

    private static string DescribeEffect(Card card)
    {
        decimal percent = card.Rate * PercentScale;

        return card.Ability switch
        {
            CardAbility.BulkContract => $"<size=160%>+{percent:0.##}%</size>\n조각 매입가",
            CardAbility.Might => $"<size=160%>+{percent:0.##}%</size>\n군단 근력",
            _ => $"<size=160%>{percent:0.##}%</size>\n조각값 2배 확률",
        };
    }
}
