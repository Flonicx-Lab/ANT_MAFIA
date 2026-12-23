using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 맵에 붙는 값표 하나의 값, 색, 자리를 보여 주고 눌림을 알린다. 화면 UI라서 멀어져도 작아지지 않는다.
public class PriceTagView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private Sprite _litSurface; // 지금 살 수 있는 값표다
    [SerializeField] private Sprite _dimSurface; // 돈이 모자란 값표다. 결은 그대로이고 빛만 없는 종이다
    [SerializeField] private string _caption; // 값 위에 작게 적는 하는 일이다. 없으면 값만 적는다
    [SerializeField] private bool _isOwned; // 사는 값이 아니라 꺼낼 돈이면 센트 아래를 버린다

    private decimal _shownCost = -1m;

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

    public void Show(decimal cost, bool isAffordable, Vector2 screenPoint)
    {
        bool isChanged = cost != _shownCost || isAffordable != IsAffordable;
        IsAffordable = isAffordable;
        gameObject.SetActive(true);
        transform.position = screenPoint;

        if (!isChanged)
        {
            return;
        }

        _shownCost = cost;
        _button.image.sprite = isAffordable ? _litSurface : _dimSurface;
        // 이름은 종이 위의 글이고 값만 돈의 색이다.
        _priceLabel.color = _palette.Find(isAffordable ? UiColor.PaperInk : UiColor.LightText);
        string priceColor = ColorUtility.ToHtmlStringRGB(
            _palette.Find(isAffordable ? UiColor.PaperMoney : UiColor.Expensive));

        Money money = new(cost);
        string price = _isOwned ? money.ToOwnedText() : money.ToCostText();
        price = $"<color=#{priceColor}>{price}</color>";
        _priceLabel.text = string.IsNullOrEmpty(_caption) ? price : $"<size=67%>{_caption}</size>\n{price}";
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnButtonClicked()
    {
        Pressed?.Invoke();
    }
}
