using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 지휘 강화 버튼 두 개의 단계 점과 가격을 보여 주고, 구매 요청을 전하며, 산 순간을 버튼과 점과 개미로 알린다.
public class CommandUpgradePanel : MonoBehaviour
{
    private const float PressSeconds = 0.25f;
    private const float PressedScale = 0.9f;
    private const float FilledDotScale = 2f;

    [SerializeField] private RunDirector _director;
    [SerializeField] private Button[] _buttons; // 아래 배열까지 CommandUpgrade 순서
    [SerializeField] private TMP_Text[] _priceLabels;
    [SerializeField] private Image[] _powerDots; // 단계 순서
    [SerializeField] private Image[] _rangeDots;
    [SerializeField] private Color _filledColor = Color.white;
    [SerializeField] private Color _nextColor = Color.green;
    [SerializeField] private Color _emptyColor = Color.gray;
    [SerializeField] private Color _enabledTextColor = Color.white;
    [SerializeField] private Color _disabledTextColor = Color.gray;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.RallyStarted += Refresh;
        _director.StageChanged += Refresh;
        _buttons[(int)CommandUpgrade.Power - 1].onClick.AddListener(BuyPower);
        _buttons[(int)CommandUpgrade.Range - 1].onClick.AddListener(BuyRange);
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _director.RallyStarted -= Refresh;
        _director.StageChanged -= Refresh;
        _buttons[(int)CommandUpgrade.Power - 1].onClick.RemoveListener(BuyPower);
        _buttons[(int)CommandUpgrade.Range - 1].onClick.RemoveListener(BuyRange);
    }

    // 강화는 도넛부터 열리므로 그 전에는 버튼을 숨긴다.
    private void Refresh()
    {
        bool isShown = _director.IsRunning && _director.IsUpgradeUnlocked;

        foreach (Button button in _buttons)
        {
            button.gameObject.SetActive(isShown);
        }

        if (!isShown)
        {
            return;
        }

        RefreshButton(CommandUpgrade.Power, _powerDots);
        RefreshButton(CommandUpgrade.Range, _rangeDots);
    }

    private void RefreshButton(CommandUpgrade upgrade, Image[] dots)
    {
        int index = (int)upgrade - 1; // CommandUpgrade의 0은 None이다
        int level = _director.CommandLevels.GetLevel(upgrade);

        for (int i = 0; i < dots.Length; i++)
        {
            Color emptyColor = i == level ? _nextColor : _emptyColor;
            dots[i].color = i < level ? _filledColor : emptyColor;
        }

        bool hasNext = _director.TryGetUpgradeCost(upgrade, out Money cost);
        bool isAffordable = hasNext && _director.Balance.CanAfford(cost);
        _buttons[index].interactable = isAffordable;
        _priceLabels[index].text = hasNext ? $"${cost.Amount:0.##}" : "최대";
        _priceLabels[index].color = isAffordable ? _enabledTextColor : _disabledTextColor;
    }

    private void BuyPower() => Buy(CommandUpgrade.Power, _powerDots);

    private void BuyRange() => Buy(CommandUpgrade.Range, _rangeDots);

    // 거절되면 단계가 그대로이므로 아무것도 알리지 않는다.
    private void Buy(CommandUpgrade upgrade, Image[] dots)
    {
        int previousLevel = _director.CommandLevels.GetLevel(upgrade);
        _director.Upgrade(upgrade);
        int level = _director.CommandLevels.GetLevel(upgrade);

        if (level == previousLevel)
        {
            return;
        }

        StartCoroutine(PressRoutine(_buttons[(int)upgrade - 1].transform, dots[level - 1].transform));
        GlowAnts(upgrade);
    }

    // 세기는 모든 개미에게, 수는 한 번의 지휘가 닿는 만큼의 개미에게 보인다. 짐 든 개미와 암시장에 가까운 개미가 먼저다.
    private void GlowAnts(CommandUpgrade upgrade)
    {
        CargoCarrier[] carriers = _director.GetComponentsInChildren<CargoCarrier>();
        int count = upgrade == CommandUpgrade.Range
            ? _director.CommandLevels.CalculateTargetCount(carriers.Length)
            : carriers.Length;

        foreach (CargoCarrier carrier in carriers
            .OrderByDescending(ant => ant.IsCarrying)
            .ThenBy(ant => ant.transform.position.x)
            .Take(count))
        {
            // 빛은 평소에 꺼 두므로 꺼진 자식까지 찾는다.
            carrier.GetComponentInChildren<AntGlowView>(true).Play();
        }
    }

    private static IEnumerator PressRoutine(Transform button, Transform filledDot)
    {
        for (float elapsed = 0f; elapsed < PressSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float ratio = elapsed / PressSeconds;
            button.localScale = Vector3.one * Mathf.Lerp(PressedScale, 1f, ratio);
            filledDot.localScale = Vector3.one * Mathf.Lerp(FilledDotScale, 1f, ratio);
            yield return null;
        }

        button.localScale = Vector3.one;
        filledDot.localScale = Vector3.one;
    }
}
