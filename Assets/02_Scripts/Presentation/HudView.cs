using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 잔액, 근력, 영입 버튼, 집결 버튼을 보여 주고 영입과 집결 요청을 전한다.
public class HudView : MonoBehaviour
{
    private const int CentsPerUnit = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private TMP_Text _balanceLabel;
    [SerializeField] private Button _hireButton;
    [SerializeField] private TMP_Text _hireLabel;
    [SerializeField] private Button _rallyButton;
    [SerializeField] private TMP_Text _strengthLabel;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.RallyStarted += Refresh;
        _hireButton.onClick.AddListener(_director.Hire);
        _rallyButton.onClick.AddListener(_director.Rally);
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _director.RallyStarted -= Refresh;
        _hireButton.onClick.RemoveListener(_director.Hire);
        _rallyButton.onClick.RemoveListener(_director.Rally);
    }

    // 모자란 값이 필요한 값과 같아 보이지 않도록 잔액과 근력은 반올림하지 않고 버린다.
    private void Refresh()
    {
        decimal shownBalance = Truncate(_director.Balance.Amount);
        _balanceLabel.text = $"${shownBalance:0.##}";
        _hireLabel.text = $"운반개미 영입 ${_director.HireCost.Amount:0.##}";
        _hireButton.interactable = !_director.IsRallied && _director.Balance.CanAfford(_director.HireCost);

        _strengthLabel.text = $"근력 {Truncate(_director.TotalStrength):0.##}/{_director.RequiredStrength:0.##}";
        _rallyButton.interactable = _director.CanRally;
    }

    private static decimal Truncate(decimal amount) => decimal.Floor(amount * CentsPerUnit) / CentsPerUnit;
}
