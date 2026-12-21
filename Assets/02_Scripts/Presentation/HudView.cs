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
    [SerializeField] private ProgressSaver _saver;
    [SerializeField] private TMP_Text _saveLabel;
    [SerializeField] private TMP_Text _targetNameLabel; // 본체 위 표적 이름 글자
    [SerializeField] private string[] _targetNames = { "각설탕", "도넛", "수박", "자동차", "지구" }; // 서버 기획표 단계 순서

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.RallyStarted += Refresh;
        _director.StageChanged += Refresh;
        _director.SquadsChanged += Refresh;
        _saver.StatusChanged += RefreshSaveLabel;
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
        _director.StageChanged -= Refresh;
        _director.SquadsChanged -= Refresh;
        _saver.StatusChanged -= RefreshSaveLabel;
        _hireButton.onClick.RemoveListener(_director.Hire);
        _rallyButton.onClick.RemoveListener(_director.Rally);
    }

    // 모자란 값이 필요한 값과 같아 보이지 않도록 잔액과 근력은 반올림하지 않고 버린다.
    private void Refresh()
    {
        if (!_director.IsRunning)
        {
            _hireButton.interactable = false;
            _rallyButton.interactable = false;
            return;
        }

        decimal shownBalance = Truncate(_director.Balance.Amount);
        _balanceLabel.text = $"${shownBalance:0.##}";
        _hireLabel.text = $"운반개미 영입 ${_director.HireCost.Amount:0.##}";
        _hireButton.interactable = !_director.IsRallied && _director.Balance.CanAfford(_director.HireCost);

        _strengthLabel.text = $"근력 {Truncate(_director.TotalStrength):0.##}/{_director.RequiredStrength:0.##}";
        _rallyButton.interactable = _director.CanRally;
        _targetNameLabel.text = _targetNames[_director.StageIndex];
    }

    private static decimal Truncate(decimal amount) => decimal.Floor(amount * CentsPerUnit) / CentsPerUnit;

    private void RefreshSaveLabel()
    {
        _saveLabel.text = _saver.Status switch
        {
            SaveStatus.Saving => "저장 중…",
            SaveStatus.Saved => "저장됨",
            SaveStatus.Failed => "저장 실패, 다시 시도합니다",
            _ => "저장 전",
        };
    }
}
