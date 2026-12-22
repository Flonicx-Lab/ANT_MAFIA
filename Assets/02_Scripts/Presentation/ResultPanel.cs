using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 판이 끝나면 첫 개미와 군단, 다섯 표적, 결산 값, 서버 기록과 랭킹을 보여 주고, 닉네임 입력, 다시 보내기, 새 판, 로그아웃 요청을 전한다.
public class ResultPanel : MonoBehaviour
{
    private const float StampIntervalSeconds = 0.3f;
    private const string InvalidNicknameCode = "AM003";
    private const int SecondsPerMinute = 60;

    [Header("화면")]
    [SerializeField] private RunDirector _director;
    [SerializeField] private RunFinisher _finisher;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private Image _firstAnt;
    [SerializeField] private GridLayoutGroup _armyGrid;
    [SerializeField] private GameObject[] _targetStamps; // 서버 기획표 단계 순서

    [Header("결산 값")]
    [SerializeField] private TMP_Text _revenueLabel;
    [SerializeField] private TMP_Text _peakSquadLabel;
    [SerializeField] private TMP_Text _maturityLabel;
    [SerializeField] private TMP_Text _clearTimeLabel;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _newRunButton;
    [SerializeField] private Button _signOutButton;

    [Header("랭킹")]
    [SerializeField] private GameObject _nicknameGroup;
    [SerializeField] private TMP_InputField _nicknameInput;
    [SerializeField] private Button _nicknameButton;
    [SerializeField] private TMP_Text _nicknameMessageLabel; // 랭킹을 덮지 않도록 닉네임 오류는 따로 보인다
    [SerializeField] private TMP_Text _rankingLabel;

    private RunRecordRepository _repository;
    private AuthSession _session;

    private void OnEnable()
    {
        _director.RunFinished += Show;
        _finisher.StatusChanged += RefreshRecord;
        _retryButton.onClick.AddListener(_finisher.Retry);
        _nicknameButton.onClick.AddListener(OnNicknameClicked);
        _newRunButton.onClick.AddListener(Reenter);
        _signOutButton.onClick.AddListener(OnSignOutClicked);
    }

    private void OnDisable()
    {
        _director.RunFinished -= Show;
        _finisher.StatusChanged -= RefreshRecord;
        _retryButton.onClick.RemoveListener(_finisher.Retry);
        _nicknameButton.onClick.RemoveListener(OnNicknameClicked);
        _newRunButton.onClick.RemoveListener(Reenter);
        _signOutButton.onClick.RemoveListener(OnSignOutClicked);
    }

    public void Begin(RunRecordRepository repository, AuthSession session)
    {
        _repository = repository;
        _session = session;
    }

    private void Show()
    {
        ProgressSnapshot snapshot = _director.CreateSnapshot();
        _revenueLabel.text = $"총매출 ${snapshot.Revenue.Amount:0.##}";
        _peakSquadLabel.text = $"최대 군단 규모 {snapshot.PeakSquadCount}조";
        _maturityLabel.text = $"성숙 {snapshot.MaturityCount}번";
        _nicknameGroup.SetActive(false);
        _rankingLabel.text = string.Empty;
        _panel.SetActive(true);

        BuildArmy(snapshot.Squads.Count);
        RefreshRecord();
        StartCoroutine(StampTargetsRoutine());
    }

    // 군단 개미는 첫 개미를 그대로 복제하고 격자 칸을 첫 개미 크기에 맞춰, 둘이 같은 배율로 보인다.
    private void BuildArmy(int squadCount)
    {
        _armyGrid.cellSize = _firstAnt.rectTransform.sizeDelta;

        for (int i = 0; i < squadCount; i++)
        {
            Instantiate(_firstAnt, _armyGrid.transform);
        }
    }

    // 게임 시간이 멈춰 있어도 찍히도록 실제 시간으로 기다린다.
    private IEnumerator StampTargetsRoutine()
    {
        var interval = new WaitForSecondsRealtime(StampIntervalSeconds);

        foreach (GameObject stamp in _targetStamps)
        {
            stamp.SetActive(false);
        }

        foreach (GameObject stamp in _targetStamps)
        {
            yield return interval;
            stamp.SetActive(true);
        }
    }

    private void RefreshRecord()
    {
        _retryButton.gameObject.SetActive(_finisher.Status == FinishStatus.Failed);
        // 기록이 확정되기 전에는 서버에 끝난 진행이 남아 있어, 다시 들어가도 새 판이 아니라 이 결산이 열린다.
        _newRunButton.gameObject.SetActive(_finisher.Status == FinishStatus.Finished);
        _clearTimeLabel.text = _finisher.Status switch
        {
            FinishStatus.Finished => FormatRecord(_finisher.Record),
            FinishStatus.Failed => "기록을 남기지 못했습니다. 다시 보내세요.",
            _ => "서버에 기록을 남기는 중…",
        };

        if (_finisher.Status == FinishStatus.Finished)
        {
            LoadRankingAsync(true);
        }
    }

    private void OnSignOutClicked()
    {
        _session.SignOut();
        Reenter();
    }

    // 장면을 다시 열면 입장 절차가 처음부터 돈다. 진행이 지워진 계정은 새 판이 되고, 로그아웃했으면 출입증 화면이 남는다.
    private void Reenter()
    {
        _newRunButton.interactable = false;
        _signOutButton.interactable = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private async void OnNicknameClicked()
    {
        _nicknameButton.interactable = false;

        try
        {
            await _repository.SetNicknameAsync(_nicknameInput.text, destroyCancellationToken);
            _nicknameGroup.SetActive(false);
            LoadRankingAsync(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ServerException exception) when (exception.Code == InvalidNicknameCode)
        {
            _nicknameMessageLabel.text = "닉네임은 1~12자로 적으세요.";
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"닉네임을 남기지 못했습니다. 다시 누르세요. {exception.Message}", this);
            _nicknameMessageLabel.text = "닉네임을 남기지 못했습니다. 다시 누르세요.";
        }

        _nicknameButton.interactable = true;
    }

    // 닉네임이 없는 기록은 랭킹에 나오지 않으므로, 처음 결산에서만 닉네임이 있는지 함께 묻는다.
    private async void LoadRankingAsync(bool shouldCheckNickname)
    {
        try
        {
            if (shouldCheckNickname)
            {
                string nickname = await _repository.FindNicknameAsync(destroyCancellationToken);
                _nicknameGroup.SetActive(nickname == null);
            }

            List<RankingEntry> entries = await _repository.LoadRankingAsync(destroyCancellationToken);
            _rankingLabel.text = FormatRanking(entries);
        }
        catch (OperationCanceledException)
        {
            // 화면이 파괴되어 멈춘 것이므로 더 표시할 곳이 없다.
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"랭킹을 불러오지 못했습니다. {exception.Message}", this);
            _rankingLabel.text = "랭킹을 불러오지 못했습니다.";
        }
    }

    private static string FormatRecord(RunRecord record)
    {
        if (!record.IsRecorded)
        {
            return "이 판은 시작 시각이 없어 기록하지 않았습니다.";
        }

        string best = record.IsNewBest ? "최고 기록!" : $"최고 기록 {FormatSeconds(record.BestSeconds.Value)}";
        return $"클리어 시간 {FormatSeconds(record.ClearSeconds.Value)} · {best}";
    }

    private static string FormatRanking(List<RankingEntry> entries)
    {
        if (entries.Count == 0)
        {
            return "아직 랭킹에 오른 기록이 없습니다.";
        }

        var text = new StringBuilder();

        foreach (RankingEntry entry in entries)
        {
            string mark = entry.IsMine ? "▶ " : string.Empty;
            text.AppendLine($"{mark}{entry.Rank}. {entry.Nickname}  {FormatSeconds(entry.ClearSeconds)}");
        }

        return text.ToString();
    }

    // 먼저 0.1초로 반올림해야 59.97초가 「60.0초」로 보이지 않는다.
    private static string FormatSeconds(decimal seconds)
    {
        decimal rounded = Math.Round(seconds, 1, MidpointRounding.AwayFromZero);
        int minutes = (int)(rounded / SecondsPerMinute);
        return $"{minutes}분 {rounded - (minutes * SecondsPerMinute):0.0}초";
    }
}
