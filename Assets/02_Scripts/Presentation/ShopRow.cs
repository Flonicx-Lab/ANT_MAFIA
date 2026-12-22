using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 상점 줄 하나의 그림, 글, 가격 색, 설명 풍선을 보여 준다.
public class ShopRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const decimal CentsPerDollar = 100m;

    [SerializeField] private HoldButton _button;

    [Header("바탕과 그림")]
    [SerializeField] private Image _surface;
    [SerializeField] private Sprite _openSurface;
    [SerializeField] private Sprite _lockedSurface;
    [SerializeField] private Image _icon;

    [Header("글")]
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _detailLabel;
    [SerializeField] private TMP_Text _noticeLabel;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private TMP_Text _countLabel;

    [Header("글 색")]
    [SerializeField] private Color _paperTextColor;
    [SerializeField] private Color _lockedTextColor;
    [SerializeField] private Color _affordableColor;
    [SerializeField] private Color _expensiveColor;

    [Header("설명 풍선")]
    [SerializeField] private GameObject _tipBubble;
    [SerializeField] private TMP_Text _tipLabel;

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
        Color textColor = content.IsLocked ? _lockedTextColor : _paperTextColor;

        _surface.sprite = content.IsLocked ? _lockedSurface : _openSurface;
        _icon.color = content.IsLocked ? Color.black : Color.white;
        ShowText(_nameLabel, content.Name, textColor);
        ShowText(_detailLabel, content.Detail, textColor);
        ShowText(_noticeLabel, content.Notice, textColor);
        ShowText(_countLabel, content.CountText, textColor);
        ShowPrice(content, textColor);

        _tipLabel.text = content.Tip;
        ApplyTip();
        _button.SetAvailable(content.IsAvailable);
    }

    // 살 수 없는 값이 살 수 있어 보이지 않게 센트 아래를 올린다.
    private void ShowPrice(ShopRowContent content, Color textColor)
    {
        if (content.Cost == null)
        {
            ShowText(_priceLabel, content.PriceText, textColor);
            return;
        }

        decimal shownCost = Math.Ceiling(content.Cost.Value * CentsPerDollar) / CentsPerDollar;
        ShowText(_priceLabel, $"${shownCost:#,##0.##}", content.IsAffordable ? _affordableColor : _expensiveColor);
    }

    private void ApplyTip()
    {
        _tipBubble.SetActive(_isPointerOver && !string.IsNullOrEmpty(_tipLabel.text));
    }

    private static void ShowText(TMP_Text label, string text, Color color)
    {
        label.text = text;
        label.color = color;
    }
}
