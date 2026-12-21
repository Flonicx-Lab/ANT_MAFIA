using UnityEngine;
using UnityEngine.UI;

// 자동차 단계부터 방침 버튼 세 개를 나란히 보여 주고, 고른 것만 밝히며, 방침 변경 요청을 전한다.
public class PolicyPanel : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private Button _profitButton;
    [SerializeField] private Button _balanceButton;
    [SerializeField] private Button _breakthroughButton;
    [SerializeField] private Color _selectedColor = Color.white;
    [SerializeField] private Color _dimmedColor = Color.gray;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.StageChanged += Refresh;
        _profitButton.onClick.AddListener(SelectProfit);
        _balanceButton.onClick.AddListener(SelectBalance);
        _breakthroughButton.onClick.AddListener(SelectBreakthrough);
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _director.StageChanged -= Refresh;
        _profitButton.onClick.RemoveListener(SelectProfit);
        _balanceButton.onClick.RemoveListener(SelectBalance);
        _breakthroughButton.onClick.RemoveListener(SelectBreakthrough);
    }

    private void Refresh()
    {
        bool isShown = _director.IsRunning && SegmentReward.IsPolicyUnlocked(_director.StageIndex);
        _panel.SetActive(isShown);

        if (!isShown)
        {
            return;
        }

        RefreshButton(_profitButton, HirePolicy.Profit);
        RefreshButton(_balanceButton, HirePolicy.Balance);
        RefreshButton(_breakthroughButton, HirePolicy.Breakthrough);
    }

    private void RefreshButton(Button button, HirePolicy policy)
    {
        button.image.color = _director.Segments.Policy == policy ? _selectedColor : _dimmedColor;
    }

    private void SelectProfit() => _director.SetPolicy(HirePolicy.Profit);

    private void SelectBalance() => _director.SetPolicy(HirePolicy.Balance);

    private void SelectBreakthrough() => _director.SetPolicy(HirePolicy.Breakthrough);
}
