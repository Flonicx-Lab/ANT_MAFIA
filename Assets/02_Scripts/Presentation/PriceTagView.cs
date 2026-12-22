using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 맵에 붙는 값표 하나의 값, 색, 자리를 보여 주고 눌림을 알린다. 화면 UI라서 멀어져도 작아지지 않는다.
public class PriceTagView : MonoBehaviour
{
    private const decimal CentsPerDollar = 100m;
    // 살 수 없는 값표는 판까지 어두워져 살 수 있는 것만 눈에 띈다.
    private static readonly Color s_dimmed = new(0.42f, 0.34f, 0.36f);

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private UiColor _affordableText = UiColor.Affordable; // 밝은 판에는 어두운 글을 쓴다
    [SerializeField] private string _caption; // 값 위에 작게 적는 하는 일이다. 없으면 값만 적는다

    private decimal _shownCost = -1m;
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

        if (cost == _shownCost)
        {
            return;
        }

        _shownCost = cost;

        // 살 수 없는 값이 살 수 있어 보이지 않게 센트 아래를 올린다.
        string price = $"${Math.Ceiling(cost * CentsPerDollar) / CentsPerDollar:#,##0.##}";
        _priceLabel.text = string.IsNullOrEmpty(_caption) ? price : $"<size=62%>{_caption}</size>\n{price}";
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnButtonClicked()
    {
        Pressed?.Invoke();
    }
}
