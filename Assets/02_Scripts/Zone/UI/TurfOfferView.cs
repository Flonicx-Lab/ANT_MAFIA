using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 다음 구역을 차지할 두 길을 같은 크기의 두 단추로 나란히 보인다. 왼쪽은 상납금, 오른쪽은 총공격이다.
public class TurfOfferView : MonoBehaviour
{
    private const float TailInset = 150f; // 주인의 그림자가 탁자 밖으로 나가지 않게 남기는 폭이다
    // 고를 수 없는 길은 판까지 어두워져 고를 수 있는 길만 눈에 띈다.
    private static readonly Color s_dimmed = new(0.34f, 0.3f, 0.32f);
    // 질 싸움은 고를 수 있어도 눌러야 할 것처럼 보이지 않게 한 단계 가라앉힌다.
    private static readonly Color s_risky = new(0.62f, 0.55f, 0.58f);

    [SerializeField] private UiPalette _palette;
    [SerializeField] private RectTransform _shadow; // 창의 자리는 그대로이고 주인의 그림자만 주인 쪽에서 드리운다

    [Header("상납금")]
    [SerializeField] private Button _tributeButton;
    [SerializeField] private Image[] _tributeArts;
    [SerializeField] private TMP_Text _tributeCaption;
    [SerializeField] private TMP_Text _tributeLine;

    [Header("총공격")]
    [SerializeField] private Button _attackButton;
    [SerializeField] private Image[] _attackArts;
    [SerializeField] private TMP_Text _attackCaption;
    [SerializeField] private TMP_Text _attackLine;

    public event Action TributePressed;
    public event Action AttackPressed;

    private void OnEnable()
    {
        _tributeButton.onClick.AddListener(OnTributeButtonClicked);
        _attackButton.onClick.AddListener(OnAttackButtonClicked);
    }

    private void OnDisable()
    {
        _tributeButton.onClick.RemoveListener(OnTributeButtonClicked);
        _attackButton.onClick.RemoveListener(OnAttackButtonClicked);
    }

    public bool Contains(Vector2 screenPoint)
    {
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPoint);
    }

    // 열려 있는 동안 매 프레임 불러 돈, 힘, 남은 회복을 고친다.
    public void Show(HeistManager heist, Money cost, float ownerScreenX)
    {
        ShowShadow(ownerScreenX);
        ShowTribute(heist, cost);
        ShowAttack(heist);
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnTributeButtonClicked() => TributePressed?.Invoke();

    private void OnAttackButtonClicked()
    {
        SoundPlayer.Instance.PlayClick();
        AttackPressed?.Invoke();
    }

    private void ShowShadow(float ownerScreenX)
    {
        var rect = (RectTransform)transform;
        float reach = (rect.rect.width * 0.5f) - TailInset;
        float x = (ownerScreenX - rect.TransformPoint(rect.rect.center).x) / rect.lossyScale.x;
        _shadow.anchoredPosition = new Vector2(Mathf.Clamp(x, -reach, reach), _shadow.anchoredPosition.y);
    }

    // 낼 수 있으면 밝은 종이 위에 먹으로, 없으면 그늘진 종이 위에 밝은 글로 적는다.
    private void ShowTribute(HeistManager heist, Money cost)
    {
        bool canPay = heist.Money.CanPay(cost);
        ShowButton(_tributeButton, _tributeArts, canPay, Color.white);
        _tributeCaption.color = _palette.Find(canPay ? UiColor.PaperInk : UiColor.LightText);
        _tributeLine.color = _palette.Find(canPay ? UiColor.PaperMoney : UiColor.LightText);
        _tributeLine.text = canPay
            ? $"{cost.ToCostText()} · 전투 없음"
            : $"{cost.Subtract(heist.Money.Balance).ToCostText()} 부족";
    }

    private void ShowAttack(HeistManager heist)
    {
        HeistFailure failure = heist.Zone.CheckAttack();
        bool canAttack = failure == HeistFailure.None;
        bool isLosing = heist.Zone.War.Odds == FightOdds.Losing;
        ShowButton(_attackButton, _attackArts, canAttack, isLosing ? s_risky : Color.white);
        _attackCaption.color = _palette.Find(UiColor.LightText);
        _attackLine.color = _palette.Find(UiColor.LightText);
        _attackLine.text = failure switch
        {
            HeistFailure.None => DescribeFight(heist.Zone.War),
            HeistFailure.Recovering => $"회복 중 · {Math.Ceiling(heist.Zone.War.RecoveryRemainingSeconds)}초",
            HeistFailure.NotEnoughAnts => "싸울 개미 없음",
            _ => "전투 중"
        };
    }

    private static string DescribeFight(TurfWar war)
    {
        string odds = war.Odds switch
        {
            FightOdds.Winning => "승리 예상",
            FightOdds.Close => "접전",
            _ => "패배 예상"
        };

        return $"{war.CrewStrength} 대 {war.OwnerStrength}\n{odds}";
    }

    private static void ShowButton(Button button, Image[] arts, bool isUsable, Color usableColor)
    {
        button.interactable = isUsable;

        foreach (Image art in arts)
        {
            art.color = isUsable ? usableColor : s_dimmed;
        }
    }
}
