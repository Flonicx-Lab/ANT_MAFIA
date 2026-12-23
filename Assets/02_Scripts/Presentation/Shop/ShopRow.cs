using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 상점 줄 하나의 그림, 글, 가격 색, 설명 풍선을 보여 준다.
public class ShopRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float ShadeRatio = 0.6f;
    private const float SilhouetteAlpha = 0.55f;
    private const float GlowAlpha = 0.2f;

    [SerializeField] private HoldButton _button;

    [Header("바탕과 그림")]
    [SerializeField] private Image _surface;
    [SerializeField] private Sprite _litSurface; // 지금 살 수 있는 줄이다
    [SerializeField] private Sprite _dimSurface; // 지금은 사지 못하는 줄이다
    [SerializeField] private Sprite _lockedSurface;
    [SerializeField] private Image _icon;
    [SerializeField] private Image _iconGlow; // 검은 종이 위에서 검보라 개미가 보이게 뒤에 번지는 빛이다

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

    // 목록이 구르는 동안에도 풍선이 줄을 따라가며 값표를 비켜 간다.
    private void LateUpdate()
    {
        if (_isPointerOver)
        {
            ApplyTip();
        }
    }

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

    // 그림도 줄의 종이와 같은 빛을 받는다. 잠긴 줄은 그림자만 남긴다.
    private void ApplyIconLight(ShopRowContent content)
    {
        _iconGlow.enabled = _icon.enabled && !content.IsLocked;

        if (content.IsLocked)
        {
            _icon.color = new Color(0f, 0f, 0f, SilhouetteAlpha);
            return;
        }

        float lightRatio = content.IsAvailable ? 1f : ShadeRatio;
        _icon.color = Color.Lerp(Color.black, Color.white, lightRatio);
        Color glow = _palette.Find(UiColor.Affordable);
        glow.a = GlowAlpha * lightRatio;
        _iconGlow.color = glow;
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
        _tip.Show(_isPointerOver && !string.IsNullOrEmpty(_tipText) ? _tipText : null, this,
            TipBubbleView.FindArea((RectTransform)transform));
    }

    private static UiColor FindTextColor(ShopRowContent content)
    {
        if (content.IsLocked)
        {
            return UiColor.LockedText;
        }

        return content.IsAvailable ? UiColor.LightText : UiColor.DimText;
    }

    // 외상으로 놓는 줄은 돈이 모자라도 살 수 있는 색이다.
    private static UiColor FindPriceColor(ShopRowContent content)
    {
        return content.IsAvailable || content.IsAffordable ? UiColor.Affordable : UiColor.Expensive;
    }

    private static void ShowText(TMP_Text label, string text, Color color)
    {
        label.text = text;
        label.color = color;
    }
}
