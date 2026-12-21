using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 합성 버튼과 후보 확인 창을 보여 주고 확정과 취소 요청을 전한다.
public class MergePanel : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private Button _mergeButton;
    [SerializeField] private GameObject _confirmPanel;
    [SerializeField] private TMP_Text _summaryLabel;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;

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
    }

    private void Refresh()
    {
        if (!_director.IsRunning)
        {
            _mergeButton.interactable = false;
            CloseConfirm();
            return;
        }

        _mergeButton.interactable = _director.CanMerge;

        if (!_director.CanMerge)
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
