using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 맵에 붙는 값표 하나의 값, 색, 자리를 보여 주고 눌림을 알린다. 화면 UI라서 멀어져도 작아지지 않는다.
public class PriceTagView : MonoBehaviour
{
    // 살 수 없는 값표는 판까지 어두워져 살 수 있는 것만 눈에 띈다. 더 밝히면 밝은 판 위의 붉은 값이 흐려진다.
    private static readonly Color s_dimmed = new(0.2f, 0.15f, 0.17f);

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private UiColor _affordableText = UiColor.Affordable; // 밝은 판에는 어두운 글을 쓴다
    [SerializeField] private string _caption; // 값 위에 작게 적는 하는 일이다. 없으면 값만 적는다
    [SerializeField] private bool _isOwned; // 사는 값이 아니라 꺼낼 돈이면 센트 아래를 버린다

    private decimal _shownCost = -1m;
    private string _effect;
    private double? _describedAmount;
    private Color _plateColor;

    public event Action Pressed;

    public bool IsAffordable { get; private set; }

    private void Awake()
    {
        _plateColor = _button.image.color;
    }

    private void OnEnable()
    {
        _button.onClick.AddListener(OnButtonClicked);
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(OnButtonClicked);
    }

    public void Show(decimal cost, bool isAffordable, Vector2 screenPoint)
    {
        IsAffordable = isAffordable;
        gameObject.SetActive(true);
        transform.position = screenPoint;
        _priceLabel.color = _palette.Find(isAffordable ? _affordableText : UiColor.Expensive);
        _button.image.color = isAffordable ? _plateColor : _plateColor * s_dimmed;

        if (cost != _shownCost)
        {
            _shownCost = cost;
            Write();
        }
    }

    // 값 아래에 지금 값과 산 뒤 값을 적는다. 매 프레임 불러도 지금 값이 바뀔 때만 글을 새로 만든다.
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
        Money money = new(_shownCost);
        string price = _isOwned ? money.ToOwnedText() : money.ToCostText();
        string text = string.IsNullOrEmpty(_caption) ? price : $"<size=72%>{_caption}</size>\n{price}";
        _priceLabel.text = string.IsNullOrEmpty(_effect) ? text : $"{text}\n<size=72%>{_effect}</size>";
    }

    private void OnButtonClicked()
    {
        Pressed?.Invoke();
    }
}
