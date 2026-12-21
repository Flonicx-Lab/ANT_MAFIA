using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 잔액, 근력, 영입 버튼, 자동 영입 버튼, 집결 버튼을 보여 주고 영입, 자동 영입 일시정지, 집결 요청을 전한다.
public class HudView : MonoBehaviour
{
    private const int CentsPerUnit = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private TMP_Text _balanceLabel;
    [SerializeField] private Button _hireButton;
    [SerializeField] private TMP_Text _hireLabel;
    [SerializeField] private Button _autoHireButton;
    [SerializeField] private TMP_Text _autoHireLabel;
    [SerializeField] private TMP_Text _autoHireCostLabel; // 버튼 옆 작은 글자로 다음 비용과 종류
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
        _autoHireButton.onClick.AddListener(ToggleAutoHire);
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
        _autoHireButton.onClick.RemoveListener(ToggleAutoHire);
        _rallyButton.onClick.RemoveListener(_director.Rally);
    }

    // 모자란 값이 필요한 값과 같아 보이지 않도록 잔액과 근력은 반올림하지 않고 버린다.
    private void Refresh()
    {
        bool isAutoHireUnlocked = _director.IsRunning && AutoHire.IsUnlocked(_director.StageIndex);
        _autoHireButton.gameObject.SetActive(isAutoHireUnlocked);
        _autoHireCostLabel.gameObject.SetActive(isAutoHireUnlocked);

        if (!_director.IsRunning)
        {
            _hireButton.interactable = false;
            _rallyButton.interactable = false;
            return;
        }

        RefreshAutoHire();

        decimal shownBalance = Truncate(_director.Balance.Amount);
        _balanceLabel.text = $"${shownBalance:0.##}";
        _hireLabel.text = $"운반개미 영입 ${_director.HireCost.Amount:0.##}";
        _hireButton.interactable = !_director.IsRallied && _director.Balance.CanAfford(_director.HireCost);

        _strengthLabel.text = $"근력 {Truncate(_director.TotalStrength):0.##}/{_director.RequiredStrength:0.##}";
        _rallyButton.interactable = _director.CanRally;
        _targetNameLabel.text = _targetNames[_director.StageIndex];
    }

    // 자동 영입은 영입가 바탕이 같아 수동 영입 가격을 그대로 보여 준다.
    private void RefreshAutoHire()
    {
        AutoHire autoHire = _director.AutoHire;
        string kindName = autoHire.NextKind == AntKind.Soldier ? "장수개미" : "운반개미";
        _autoHireLabel.text = autoHire.IsPaused ? "자동 영입 멈춤" : "자동 영입 켜짐";
        _autoHireCostLabel.text = $"다음 {kindName} ${_director.HireCost.Amount:0.##}";
    }

    private void ToggleAutoHire()
    {
        _director.AutoHire.TogglePause();
        Refresh();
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
