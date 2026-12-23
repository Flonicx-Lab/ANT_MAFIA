using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 결산에서 첫 개미와 군단, 다섯 표적, 서버 기록과 랭킹을 보여 주고, 닉네임 입력, 다시 보내기, 새 판, 로그아웃 요청을 전한다.
public class ResultPanel : MonoBehaviour
{
    private const float StampIntervalSeconds = 0.3f;
    private const string InvalidNicknameCode = "AM003";
    private const int SecondsPerMinute = 60;

    [Header("화면")]
    [SerializeField] private RunFinisher _finisher;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private ArmyView _army;
    [SerializeField] private ArmyBowView _henchmen;
    [SerializeField] private GameObject[] _targetStamps; // 서버 기획표 단계 순서

    [Header("결산 값")]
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
        _finisher.StatusChanged += RefreshRecord;
        _retryButton.onClick.AddListener(OnRetryClicked);
        _nicknameButton.onClick.AddListener(OnNicknameClicked);
        _newRunButton.onClick.AddListener(OnNewRunClicked);
        _signOutButton.onClick.AddListener(OnSignOutClicked);
    }

    private void OnDisable()
    {
        _finisher.StatusChanged -= RefreshRecord;
        _retryButton.onClick.RemoveListener(OnRetryClicked);
        _nicknameButton.onClick.RemoveListener(OnNicknameClicked);
        _newRunButton.onClick.RemoveListener(OnNewRunClicked);
        _signOutButton.onClick.RemoveListener(OnSignOutClicked);
    }

    public void Begin(RunRecordRepository repository, AuthSession session)
    {
        _repository = repository;
        _session = session;
    }

    // 표적은 결산이 다 드러난 뒤부터 찍는다.
    public void Show(IReadOnlyList<ColonyAnt> ants, IReadOnlyList<Henchman> hired, float stampDelaySeconds)
    {
        // 두 번 열면 군단이 겹쳐 그려진다.
        if (_panel.activeSelf)
        {
            return;
        }

        _nicknameGroup.SetActive(false);
        _rankingLabel.text = string.Empty;
        _panel.SetActive(true);
        SoundPlayer.Instance.BeginResult();

        _army.Show(ants, hired);
        RefreshRecord();
        StartCoroutine(StampTargetsRoutine(stampDelaySeconds));
    }

    // 게임 시간이 멈춰 있어도 찍히도록 실제 시간으로 기다린다.
    private IEnumerator StampTargetsRoutine(float delaySeconds)
    {
        var interval = new WaitForSecondsRealtime(StampIntervalSeconds);

        foreach (GameObject stamp in _targetStamps)
        {
            stamp.SetActive(false);
        }

        yield return new WaitForSecondsRealtime(delaySeconds);

        foreach (GameObject stamp in _targetStamps)
        {
            yield return interval;
            stamp.SetActive(true);
            SoundPlayer.Instance.Play(SoundCue.Stamp);
        }

        yield return interval;
        yield return _henchmen.BowRoutine();
        SoundPlayer.Instance.EndStamps();
    }

    private void RefreshRecord()
    {
        _retryButton.gameObject.SetActive(_finisher.Status == FinishStatus.Failed);
        // 기록이 확정되기 전에는 서버에 끝난 진행이 남아 있어, 다시 들어가도 새 판이 아니라 이 결산이 열린다.
        _newRunButton.gameObject.SetActive(_finisher.Status == FinishStatus.Finished);
        _clearTimeLabel.text = _finisher.Status switch
        {
            FinishStatus.Finished => FormatRecord(_finisher.Record),
            FinishStatus.Failed => "저장에 실패했습니다. 다시 시도해 주세요.",
            _ => "기록 저장 중…",
        };

        if (_finisher.Status == FinishStatus.Finished)
        {
            LoadRankingAsync(true);
        }
    }

    private void OnRetryClicked()
    {
        SoundPlayer.Instance.PlayClick();
        _finisher.Retry();
    }

    private void OnNewRunClicked()
    {
        SoundPlayer.Instance.PlayClick();
        Reenter();
    }

    private void OnSignOutClicked()
    {
        SoundPlayer.Instance.PlayClick();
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
        SoundPlayer.Instance.PlayClick();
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
            _nicknameMessageLabel.text = "닉네임은 1~12자로 입력해 주세요.";
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"닉네임을 남기지 못했습니다. 다시 누르세요. {exception.Message}", this);
            _nicknameMessageLabel.text = "등록에 실패했습니다. 다시 시도해 주세요.";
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
            return "시작 시간을 확인할 수 없어 기록되지 않았습니다.";
        }

        string best = record.IsNewBest ? "최고 기록!" : $"최고 기록 {FormatSeconds(record.BestSeconds.Value)}";
        return $"클리어 시간 {FormatSeconds(record.ClearSeconds.Value)} · {best}";
    }

    private static string FormatRanking(List<RankingEntry> entries)
    {
        if (entries.Count == 0)
        {
            return "아직 등록된 기록이 없습니다.";
        }

        var text = new StringBuilder();

        foreach (RankingEntry entry in entries)
        {
            string mark = entry.IsMine ? "▶ " : string.Empty;
            // 이름은 왼쪽, 시간은 오른쪽 끝에 맞추려고 같은 줄에 두 번 적는다.
            text.Append($"<align=left>{mark}{entry.Rank}. {entry.Nickname}<line-height=0>\n");
            text.AppendLine($"<align=right>{FormatSeconds(entry.ClearSeconds)}<line-height=90%>");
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
