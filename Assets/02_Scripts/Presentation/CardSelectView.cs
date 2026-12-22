using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고를 카드가 떠 있는 동안 카드마다 능력 그림, 이름, 효과 문장, 등급을 보여 주고 고른 카드를 전한다.
public class CardSelectView : MonoBehaviour
{
    private const int PercentScale = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 카드가 없을 때도 이벤트를 받는다
    [SerializeField] private Button[] _cardButtons;
    [SerializeField] private TMP_Text[] _nameLabels; // 아래 배열까지 모두 버튼과 같은 순서
    [SerializeField] private TMP_Text[] _effectLabels;
    [SerializeField] private TMP_Text[] _gradeLabels;
    [SerializeField] private Image[] _cardIcons;
    [SerializeField] private Sprite[] _gradePlates; // 일반, 희귀, 전설 순서
    [SerializeField] private Color[] _gradeColors; // 일반, 희귀, 전설 순서
    [SerializeField] private Sprite[] _abilityIcons; // CardAbility 순서에서 None을 뺀 것
    [SerializeField] private Color _emphasisColor = new Color32(0x3B, 0x77, 0x60, 0xFF); // 효과 문장의 수치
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
        _nameLabels[index].text = DescribeName(card.Ability);
        _effectLabels[index].text = DescribeEffect(card);
        _gradeLabels[index].text = DescribeGrade(card.Grade);
        _gradeLabels[index].color = _gradeColors[(int)card.Grade];
        _cardIcons[index].sprite = _abilityIcons[(int)card.Ability - 1];
        _cardIcons[index].color = isGolden ? _goldenColor : Color.white;
        _cardIcons[index].rectTransform.localScale = Vector3.one * (isGolden ? _goldenIconScale : 1f);
    }

    private string DescribeEffect(Card card)
    {
        string percent = Emphasize($"{card.Rate * PercentScale:0.##}%");

        return card.Ability switch
        {
            CardAbility.BulkContract => $"조각을 {percent}\n비싸게 판다",
            CardAbility.Might => $"모든 개미의 힘이\n{percent} 세진다",
            _ => $"조각 {Emphasize(DescribeCount(1m / card.Rate))} 중 하나를\n{Emphasize("두 배")}로 판다",
        };
    }

    private string Emphasize(string text)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(_emphasisColor)}><b>{text}</b></color>";
    }

    // 황금 짐의 확률은 「몇 개 중 하나」로 읽는 편이 쉽다.
    private static string DescribeCount(decimal count)
    {
        return count switch
        {
            20m => "스무 개",
            10m => "열 개",
            5m => "다섯 개",
            _ => $"{count:0.##}개",
        };
    }

    private static string DescribeName(CardAbility ability)
    {
        return ability switch
        {
            CardAbility.BulkContract => "단체 계약",
            CardAbility.Might => "괴력",
            _ => "황금 짐",
        };
    }

    private static string DescribeGrade(AntGrade grade)
    {
        return grade switch
        {
            AntGrade.Common => "일반",
            AntGrade.Rare => "희귀",
            _ => "전설",
        };
    }
}
