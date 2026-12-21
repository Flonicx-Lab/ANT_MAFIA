using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 합성 버튼과 후보 확인 창, 자동 합성 상한 버튼을 보여 주고 확정·취소·상한 전환 요청을 전한다.
public class MergePanel : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private Button _mergeButton;
    [SerializeField] private GameObject _confirmPanel;
    [SerializeField] private TMP_Text _summaryLabel;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button _autoMergeButton;
    [SerializeField] private TMP_Text _autoMergeLabel;

    private MergePair _pendingPair;
    private bool _hasPendingPair;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.RallyStarted += OnRallyStarted;
        _director.StageChanged += Refresh;
        _director.SquadsChanged += Refresh;
        _mergeButton.onClick.AddListener(OpenConfirm);
        _confirmButton.onClick.AddListener(Confirm);
        _cancelButton.onClick.AddListener(CloseConfirm);
        _autoMergeButton.onClick.AddListener(ToggleAutoMerge);
    }

    private void Start()
    {
        CloseConfirm();
        Refresh();
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _director.RallyStarted -= OnRallyStarted;
        _director.StageChanged -= Refresh;
        _director.SquadsChanged -= Refresh;
        _mergeButton.onClick.RemoveListener(OpenConfirm);
        _confirmButton.onClick.RemoveListener(Confirm);
        _cancelButton.onClick.RemoveListener(CloseConfirm);
        _autoMergeButton.onClick.RemoveListener(ToggleAutoMerge);
    }

    private void Refresh()
    {
        bool isAutoMergeUnlocked = _director.IsRunning && AutoMerge.IsUnlocked(_director.StageIndex);
        _autoMergeButton.gameObject.SetActive(isAutoMergeUnlocked);

        if (!_director.IsRunning)
        {
            _mergeButton.interactable = false;
            CloseConfirm();
            return;
        }

        _autoMergeLabel.text = $"자동 합성: {GetGradeName(_director.AutoMerge.MaxResultGrade)}까지";

        _mergeButton.interactable = _director.CanMerge;

        // 확인 창이 떠 있는 동안 자동 합성이 같은 쌍을 먼저 예약할 수 있으므로, 보여 준 쌍이 후보가 아니면 닫는다.
        bool isPendingPairStale = _hasPendingPair
            && (!_director.TryFindMergeCandidate(out MergePair current)
                || !current.Matches(_pendingPair.FirstSquadId, _pendingPair.SecondSquadId));

        if (isPendingPairStale)
        {
            CloseConfirm();
        }
    }

    private void OnRallyStarted()
    {
        CloseConfirm();
        Refresh();
    }

    private void OpenConfirm()
    {
        if (!_director.IsRunning || !_director.TryFindMergeCandidate(out MergePair pair))
        {
            Refresh();
            return;
        }

        _pendingPair = pair;
        _hasPendingPair = true;
        _summaryLabel.text = FormatSummary(pair);
        _confirmPanel.SetActive(true);
    }

    private void Confirm()
    {
        if (_hasPendingPair)
        {
            _director.ReserveMerge(_pendingPair);
        }

        CloseConfirm();
        Refresh();
    }

    private void ToggleAutoMerge()
    {
        _director.AutoMerge.ToggleMaxResultGrade();
        Refresh();
    }

    private void CloseConfirm()
    {
        _hasPendingPair = false;
        _confirmPanel.SetActive(false);
    }

    private static string FormatSummary(MergePair pair)
    {
        string kindName = GetKindName(pair.Kind);
        string currentGrade = GetGradeName(pair.CurrentGrade);
        string resultGrade = GetGradeName(pair.ResultGrade);

        return $"{currentGrade} {kindName} 2조 → {resultGrade} {kindName} 1조\n지금 -10%, 활동 30초 뒤 +8%";
    }

    private static string GetKindName(AntKind kind)
    {
        return kind switch
        {
            AntKind.Soldier => "장수개미",
            _ => "운반개미",
        };
    }

    private static string GetGradeName(AntGrade grade)
    {
        return grade switch
        {
            AntGrade.Rare => "희귀",
            AntGrade.Legendary => "전설",
            _ => "일반",
        };
    }
}
