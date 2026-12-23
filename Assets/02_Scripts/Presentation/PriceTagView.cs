using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 맵에 붙는 값표 하나의 값, 색, 자리를 보여 주고 눌림을 알린다. 화면 UI라서 멀어져도 작아지지 않는다.
public class PriceTagView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float NoteMargin = 18f; // 글이 끈 구멍과 찢긴 끝에 닿지 않게 양쪽을 더해 남기는 폭이다

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private Sprite _litSurface; // 지금 살 수 있는 값표다
    [SerializeField] private Sprite _dimSurface; // 돈이 모자란 값표다. 결은 그대로이고 빛만 없는 종이다
    [SerializeField] private string _caption; // 값 위에 작게 적는 하는 일이다. 없으면 값만 적는다
    [SerializeField] private bool _isOwned; // 사는 값이 아니라 꺼낼 돈이면 센트 아래를 버린다

    private decimal _shownCost = -1m;
    private string _effect;
    private double? _describedAmount;
    private float _minWidth;
    private float _minLabelWidth;
    private float _labelLeft;
    private float _stringX; // 끈이 묶인 자리다. 꼬리표가 길어져도 왼쪽 끝에서 그대로다

    public event Action Pressed;

    public bool IsAffordable { get; private set; }

    // 마우스가 올라와 있다.
    public bool IsPointed { get; private set; }

    private void Awake()
    {
        var plate = (RectTransform)transform;
        _minWidth = plate.rect.width;
        RectTransform label = _priceLabel.rectTransform;
        _minLabelWidth = label.rect.width;
        _labelLeft = label.localPosition.x + label.rect.xMin - plate.rect.xMin;
        _stringX = plate.pivot.x * _minWidth;
    }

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

        if (isChanged)
        {
            _shownCost = cost;
            _button.image.sprite = isAffordable ? _litSurface : _dimSurface;
            Write();
        }
    }

    // 값 위에 지금 값과 산 뒤 값을 적는다. 매 프레임 불러도 지금 값이 바뀔 때만 글을 새로 만든다.
    public void Describe(HeistPurchase purchase, EffectMeter meter)
    {
        double amount = meter.Measure(purchase);

        if (amount != _describedAmount)
        {
            _describedAmount = amount;
            _effect = EffectGuide.Describe(purchase, meter, false);
            Write();
        }
    }

    public void Hide() => gameObject.SetActive(false);

    private void Write()
    {
        // 이름과 효과는 종이 위의 글이고 값만 돈의 색이다.
        _priceLabel.color = _palette.Find(IsAffordable ? UiColor.PaperInk : UiColor.LightText);
        string priceColor = ColorUtility.ToHtmlStringRGB(
            _palette.Find(IsAffordable ? UiColor.PaperMoney : UiColor.Expensive));

        Money money = new(_shownCost);
        string price = _isOwned ? money.ToOwnedText() : money.ToCostText();
        price = $"<color=#{priceColor}>{price}</color>";
        string note = $"{_caption} {_effect}".Trim();
        _priceLabel.text = note.Length == 0 ? price : $"<size=67%>{note}</size>\n{price}";

        if (_effect != null)
        {
            FitWidth();
        }
    }

    // 효과 줄은 값에 따라 길이가 달라, 글이 종이 밖으로 나가지 않게 꼬리표의 종이만 오른쪽으로 늘린다.
    private void FitWidth()
    {
        var plate = (RectTransform)transform;
        float needed = _priceLabel.GetPreferredValues(_priceLabel.text).x + NoteMargin;
        float extra = Mathf.Max(0f, needed - _minLabelWidth);
        float width = _minWidth + extra;
        plate.pivot = new Vector2(_stringX / width, plate.pivot.y);
        plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        _priceLabel.rectTransform.SetInsetAndSizeFromParentEdge(
            RectTransform.Edge.Left, _labelLeft, _minLabelWidth + extra);
    }

    private void OnButtonClicked()
    {
        Pressed?.Invoke();
    }
}
