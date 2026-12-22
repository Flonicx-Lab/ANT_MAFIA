using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 맵에 붙는 값표 하나의 값, 색, 자리를 보여 주고 눌림을 알린다. 화면 UI라서 멀어져도 작아지지 않는다.
public class PriceTagView : MonoBehaviour
{
    private const decimal CentsPerDollar = 100m;

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private string _caption; // 값 위에 작게 적는 하는 일이다. 없으면 값만 적는다

    private decimal _shownCost = -1m;

    public event Action Pressed;

    public bool IsAffordable { get; private set; }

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
        _priceLabel.color = _palette.Find(isAffordable ? UiColor.Affordable : UiColor.Expensive);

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
