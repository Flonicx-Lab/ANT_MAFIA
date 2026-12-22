using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 잔액, 근력, 영입·자동 영입·집결 버튼, 저장 실패를 보여 주고 영입, 자동 영입 일시정지, 집결 요청을 전한다.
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
    [SerializeField] private GameObject _saveNotice; // 저장에 실패한 동안만 보인다

    [Header("자동 영입 켜짐과 꺼짐")]
    [SerializeField] private Sprite _autoHireOnPlate;
    [SerializeField] private Sprite _autoHireOffPlate;
    [SerializeField] private Color _autoHireOnTextColor = Color.white;
    [SerializeField] private Color _autoHireOffTextColor = Color.black;

    private bool _hasSaveFailed;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.RallyStarted += Refresh;
        _director.StageChanged += Refresh;
        _director.SquadsChanged += Refresh;
        _director.CardOfferChanged += RefreshSaveLabel;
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
        _director.CardOfferChanged -= RefreshSaveLabel;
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
        _hireLabel.text = $"운반개미 영입\n${_director.HireCost.Amount:0.##}";
        _hireButton.interactable = !_director.IsRallied && _director.Balance.CanAfford(_director.HireCost);

        _strengthLabel.text = $"근력 {Truncate(_director.TotalStrength):0.##}/{_director.RequiredStrength:0.##}";
        _rallyButton.interactable = _director.CanRally;
    }

    // 자동 영입은 영입가 바탕이 같아 수동 영입 가격을 그대로 보여 준다.
    private void RefreshAutoHire()
    {
        AutoHire autoHire = _director.AutoHire;
        string kindName = autoHire.GetNextKind(_director.Segments.Policy) == AntKind.Soldier ? "장수개미" : "운반개미";
        _autoHireLabel.text = autoHire.IsPaused ? "자동 영입 꺼짐" : "자동 영입 켜짐";
        _autoHireLabel.color = autoHire.IsPaused ? _autoHireOffTextColor : _autoHireOnTextColor;
        _autoHireButton.image.sprite = autoHire.IsPaused ? _autoHireOffPlate : _autoHireOnPlate;
        _autoHireCostLabel.text = $"다음 {kindName} ${_director.HireCost.Amount:0.##}";
    }

    private void ToggleAutoHire()
    {
        _director.AutoHire.TogglePause();
        Refresh();
    }

    private static decimal Truncate(decimal amount) => decimal.Floor(amount * CentsPerUnit) / CentsPerUnit;

    // 다시 보내는 중에도 실패 표시를 남기고, 서버가 받은 뒤에만 지운다. 카드를 고르는 동안에는 가린다.
    private void RefreshSaveLabel()
    {
        if (_saver.Status == SaveStatus.Failed)
        {
            _hasSaveFailed = true;
        }
        else if (_saver.Status == SaveStatus.Saved)
        {
            _hasSaveFailed = false;
        }

        _saveNotice.SetActive(_hasSaveFailed && !_director.IsChoosingCard);
    }
}
