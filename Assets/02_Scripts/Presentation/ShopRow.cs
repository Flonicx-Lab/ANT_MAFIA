using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 상점 줄 하나의 그림, 글, 가격 색, 설명 풍선을 보여 준다.
public class ShopRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float ShadeRatio = 0.6f;
    private const float CarvedAlpha = 0.3f;
    private const float SilhouetteAlpha = 0.6f;

    [SerializeField] private HoldButton _button;

    [Header("바탕과 그림")]
    [SerializeField] private Image _surface;
    [SerializeField] private Sprite _litSurface; // 지금 살 수 있는 줄이다
    [SerializeField] private Sprite _dimSurface; // 지금은 사지 못하는 줄이다
    [SerializeField] private Sprite _lockedSurface;
    [SerializeField] private Image _icon;
    [SerializeField] private Image _iconPlate; // 어두운 줄에서도 검보라 개미가 보이게 받치는 밝은 바탕이다

    [Header("글")]
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _detailLabel;
    [SerializeField] private TMP_Text _noticeLabel;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private TMP_Text _countLabel;

    [Header("글 색")]
    [SerializeField] private UiPalette _palette;

    [Header("설명 풍선")]
    [SerializeField] private TipBubbleView _tip;

    private string _tipText;
    private bool _isPointerOver;

    private void OnDisable()
    {
        _isPointerOver = false;
        ApplyTip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerOver = true;
        ApplyTip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerOver = false;
        ApplyTip();
    }

    // null이면 그림 자리를 비운다.
    public void SetIcon(Sprite sprite)
    {
        _icon.sprite = sprite;
        _icon.enabled = sprite != null;
    }

    public void Show(ShopRowContent content)
    {
        Color textColor = _palette.Find(FindTextColor(content));

        _surface.sprite = FindSurface(content);
        ApplyIconLight(content);
        ShowText(_nameLabel, content.Name, textColor);
        ShowText(_detailLabel, content.Detail, textColor);
        ShowText(_noticeLabel, content.Notice, textColor);
        ShowText(_countLabel, content.CountText, textColor);
        ShowPrice(content, textColor);

        _tipText = content.Tip;
        ApplyTip();
        _button.SetAvailable(content.IsAvailable);
    }

    private void ShowPrice(ShopRowContent content, Color textColor)
    {
        if (content.Cost == null)
        {
            ShowText(_priceLabel, content.PriceText, textColor);
            return;
        }

        ShowText(_priceLabel, new Money(content.Cost.Value).ToCostText(), _palette.Find(FindPriceColor(content)));
    }

    // 그림도 줄의 종이와 같은 빛을 받는다. 잠긴 줄은 나무에 새긴 윤곽만 남긴다.
    private void ApplyIconLight(ShopRowContent content)
    {
        _iconPlate.enabled = _icon.enabled;

        if (content.IsLocked)
        {
            Color carved = _palette.Find(UiColor.LockedText);
            carved.a = CarvedAlpha;
            _iconPlate.color = carved;
            _icon.color = new Color(0f, 0f, 0f, SilhouetteAlpha);
            return;
        }

        var light = Color.Lerp(Color.black, Color.white, content.IsAvailable ? 1f : ShadeRatio);
        _iconPlate.color = _palette.Find(UiColor.CardPaper) * light;
        _icon.color = light;
    }

    private Sprite FindSurface(ShopRowContent content)
    {
        if (content.IsLocked)
        {
            return _lockedSurface;
        }

        return content.IsAvailable ? _litSurface : _dimSurface;
    }

    private void ApplyTip()
    {
        _tip.Show(_isPointerOver && !string.IsNullOrEmpty(_tipText) ? _tipText : null, this);
    }

    private static UiColor FindTextColor(ShopRowContent content)
    {
        if (content.IsLocked)
        {
            return UiColor.LockedText;
        }

        return content.IsAvailable ? UiColor.PaperInk : UiColor.LightText;
    }

    // 외상으로 놓는 줄은 돈이 모자라도 불이 비친 종이라 종이 위의 색을 쓴다.
    private static UiColor FindPriceColor(ShopRowContent content)
    {
        if (content.IsAvailable)
        {
            return UiColor.PaperMoney;
        }

        return content.IsAffordable ? UiColor.Affordable : UiColor.Expensive;
    }

    private static void ShowText(TMP_Text label, string text, Color color)
    {
        label.text = text;
        label.color = color;
    }
}
