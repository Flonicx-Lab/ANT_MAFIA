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
    [SerializeField] private Color _affordableColor;
    [SerializeField] private Color _expensiveColor;

    private decimal _shownCost = -1m;

    public event Action Pressed;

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
        gameObject.SetActive(true);
        transform.position = screenPoint;
        _priceLabel.color = isAffordable ? _affordableColor : _expensiveColor;

        if (cost == _shownCost)
        {
            return;
        }

        _shownCost = cost;

        // 살 수 없는 값이 살 수 있어 보이지 않게 센트 아래를 올린다.
        _priceLabel.text = $"${Math.Ceiling(cost * CentsPerDollar) / CentsPerDollar:#,##0.##}";
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnButtonClicked()
    {
        Pressed?.Invoke();
    }
}
