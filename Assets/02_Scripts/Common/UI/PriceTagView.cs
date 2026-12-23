using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 맵에 붙는 값표 하나의 값, 색, 자리를 보여 주고 눌림을 알린다. 화면 UI라서 멀어져도 작아지지 않는다.
public class PriceTagView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float PulseSpeed = 6f; // 1초에 한 번쯤 커졌다 작아진다
    private const float PulseRatio = 0.14f;
    private const int NoticeLineHeight = 14; // 두 줄로 적어도 종이의 아래 테두리에 닿지 않는다

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private Sprite _litSurface; // 지금 살 수 있는 값표다
    [SerializeField] private Sprite _dimSurface; // 돈이 모자란 값표다. 결은 그대로이고 빛만 없는 종이다
    [SerializeField] private string _caption; // 값 위에 작게 적는 하는 일이다. 없으면 값만 적는다

    private decimal _shownCost = -1m;
    private string _shownNotice;
    private float _pulseAge;

    public event Action Pressed;

    public bool IsAffordable { get; private set; }

    // 마우스가 올라와 있다.
    public bool IsPointed { get; private set; }

    private void OnEnable()
    {
        _button.onClick.AddListener(OnButtonClicked);
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(OnButtonClicked);
        IsPointed = false;
    }

    public void OnPointerEnter(PointerEventData eventData) => IsPointed = true;

    public void OnPointerExit(PointerEventData eventData) => IsPointed = false;

    // 매 프레임 부른다. 다 산 값표만 떼고, 아직 못 사는 것은 언제 살 수 있는지 적어 걸어 둔다.
    public void Follow(HeistManager heist, HeistPurchase purchase, Vector2 screenPoint)
    {
        HeistFailure offer = heist.Shop.Levels.CheckOffer(purchase, heist.Zone.StageIndex);

        if (heist.IsFinished || offer == HeistFailure.MaxReached)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        transform.position = screenPoint;
        Money cost = heist.Shop.GetCost(purchase);
        string notice = offer == HeistFailure.None
            ? null
            : ShopRowContent.DescribeStageLock(heist.Shop.Levels.FindOpenStageIndex(purchase));
        Show(cost.Amount, notice, notice == null && heist.Money.CanPay(cost));
    }

    // 개미굴 확장이 아닌 것을 파는 값표에 매 프레임 부른다.
    public void Follow(Money cost, bool isAffordable, Vector2 screenPoint)
    {
        gameObject.SetActive(true);
        transform.position = screenPoint;
        Show(cost.Amount, null, isAffordable);
    }

    // 부르는 동안 매 프레임 불러 커졌다 작아지게 하고, 부르지 않으면 바로 제 크기다.
    public void Pulse(bool isCalling)
    {
        _pulseAge = isCalling ? _pulseAge + Time.deltaTime : 0f;
        float swell = (1f - Mathf.Cos(_pulseAge * PulseSpeed)) * 0.5f;
        transform.localScale = Vector3.one * (1f + (PulseRatio * swell));
    }

    private void Show(decimal cost, string notice, bool isAffordable)
    {
        if (cost == _shownCost && notice == _shownNotice && isAffordable == IsAffordable)
        {
            return;
        }

        _shownCost = cost;
        _shownNotice = notice;
        IsAffordable = isAffordable;
        _button.image.sprite = isAffordable ? _litSurface : _dimSurface;
        Write();
    }

    private void Write()
    {
        // 하는 일은 종이 위의 글이고 값만 돈의 색이다.
        _priceLabel.color = _palette.Find(IsAffordable ? UiColor.PaperInk : UiColor.LightText);
        string priceColor = ColorUtility.ToHtmlStringRGB(
            _palette.Find(IsAffordable ? UiColor.PaperMoney : UiColor.Expensive));

        // 이름이 긴 구역은 종이 밖으로 나가 줄을 바꾼다. 값은 바꾸지 않는다.
        _priceLabel.textWrappingMode = _shownNotice != null ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        string price = _shownNotice != null
            ? $"<size=60%>{KeepLastWordsTogether(_shownNotice)}</size>"
            : $"<color=#{priceColor}>{new Money(_shownCost).ToCostText()}</color>";
        string lineHeight = _shownNotice != null ? $"<line-height={NoticeLineHeight}>" : string.Empty;
        _priceLabel.text = _caption.Length == 0 ? price : $"{lineHeight}<size=75%>{_caption}</size>\n{price}";
    }

    // 「해금」만 아랫줄에 홀로 떨어지지 않게 앞 낱말과 붙여 둔다.
    private static string KeepLastWordsTogether(string notice)
    {
        string[] words = notice.Split(' ');
        string last = string.Join(" ", words[^2..]);

        return $"{notice[..^last.Length]}<nobr>{last}</nobr>";
    }

    private void OnButtonClicked()
    {
        Pressed?.Invoke();
    }
}
