using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 지구에서 고를 수 있는 작전이 있을 때만 작전 버튼 두 개와 남은 횟수를 보여 주고, 작전 요청을 전한다.
public class OperationPanel : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private Button _contractButton;
    [SerializeField] private Button _mobilizationButton;
    [SerializeField] private TMP_Text _remainingLabel;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.StageChanged += Refresh;
        _director.RallyStarted += Refresh;
        _contractButton.onClick.AddListener(SelectContract);
        _mobilizationButton.onClick.AddListener(SelectMobilization);
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _director.StageChanged -= Refresh;
        _director.RallyStarted -= Refresh;
        _contractButton.onClick.RemoveListener(SelectContract);
        _mobilizationButton.onClick.RemoveListener(SelectMobilization);
    }

    // 집결 뒤에는 도메인이 작전을 거절하므로 남은 횟수가 있어도 숨긴다.
    private void Refresh()
    {
        int availableCount = _director.IsRunning && !_director.IsRallied
            ? _director.Segments.CountAvailableOperations(_director.StageIndex)
            : 0;
        _panel.SetActive(availableCount > 0);

        if (availableCount > 0)
        {
            _remainingLabel.text = $"작전 {availableCount}번 남음";
        }
    }

    private void SelectContract() => _director.Operate(EarthOperation.SpecialContract);

    private void SelectMobilization() => _director.Operate(EarthOperation.TotalMobilization);
}
