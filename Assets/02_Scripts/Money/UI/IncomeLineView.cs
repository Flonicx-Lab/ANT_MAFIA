using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 수금개미나 카드가 주운 돈을 이름마다 더해, 보유 돈 바로 아래 한 줄에 가장 큰 것 하나만 보인다.
public class IncomeLineView : MonoBehaviour
{
    private const float GatherSeconds = 1.5f; // 이 사이에 주운 돈은 다음 글에 한꺼번에 적는다
    private const float FadeSeconds = 0.3f;
    private const decimal SmallestAmount = 0.01m;

    [SerializeField] private TMP_Text _label;

    private readonly Dictionary<string, decimal> _amountsByName = new();
    private float _age = GatherSeconds + FadeSeconds;

    private void Update()
    {
        _age += Time.deltaTime;

        if (_age >= GatherSeconds && _amountsByName.Count > 0)
        {
            ShowLargest();
        }

        _label.alpha = Mathf.Clamp01((GatherSeconds + FadeSeconds - _age) / FadeSeconds);
    }

    // 값은 외상을 갚는 데 쓰인 몫까지 더한 들어온 돈이다.
    public void Add(string sourceName, decimal received)
    {
        _amountsByName[sourceName] = _amountsByName.GetValueOrDefault(sourceName) + received;
    }

    private void ShowLargest()
    {
        string largestName = null;
        decimal largestAmount = 0m;

        foreach ((string sourceName, decimal amount) in _amountsByName)
        {
            if (amount > largestAmount)
            {
                largestName = sourceName;
                largestAmount = amount;
            }
        }

        // 1센트가 안 되는 돈은 다음에 주운 돈과 함께 적는다.
        if (largestAmount < SmallestAmount)
        {
            return;
        }

        _label.text = $"{largestName} +{new Money(largestAmount).ToOwnedText()}";
        _amountsByName.Clear();
        _age = 0f;
    }
}
