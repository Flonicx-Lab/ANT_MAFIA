using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 잔액과 영입 버튼을 보여 주고 영입 요청을 전한다.
public class HudView : MonoBehaviour
{
    private const int CentsPerUnit = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private TMP_Text _balanceLabel;
    [SerializeField] private Button _hireButton;
    [SerializeField] private TMP_Text _hireLabel;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _hireButton.onClick.AddListener(_director.Hire);
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _hireButton.onClick.RemoveListener(_director.Hire);
    }

    private void Refresh()
    {
        if (!_director.IsRunning)
        {
            _hireButton.interactable = false;
            return;
        }

        // 반올림하면 모자란 잔액이 영입가와 같아 보이므로 버린다.
        decimal shownBalance = decimal.Floor(_director.Balance.Amount * CentsPerUnit) / CentsPerUnit;
        _balanceLabel.text = $"${shownBalance:0.##}";
        _hireLabel.text = $"운반개미 영입 ${_director.HireCost.Amount:0.##}";
        _hireButton.interactable = _director.Balance.CanAfford(_director.HireCost);
    }
}
