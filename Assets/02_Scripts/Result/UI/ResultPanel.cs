using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 결산의 신문을 펼치고, 기사와 서버 기록, 랭킹을 채우고, 닉네임 입력, 다시 보내기, 새 판, 로그아웃 요청을 전한다.
public class ResultPanel : MonoBehaviour
{
    private const string InvalidNicknameCode = "AM003";
    private const int RankingRowCount = 10; // 서버가 주는 순위의 수다
    private const string EmptyRow = ". . . . . . . . . .";

    [Header("화면")]
    [SerializeField] private RecordManager _finisher;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private NewspaperView _newspaper;

    [Header("기사와 결산 값")]
    [SerializeField] private TMP_Text _articleLabel;
    [SerializeField] private TMP_Text _briefsLabel;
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
    [SerializeField] private TMP_Text _rankingMessageLabel; // 순위를 못 받아도 빈 순위표는 남는다

    private RunRecordRepository _repository;
    private AuthSession _session;
    private RunNews _news;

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

    // 찍은 사진이 없으면 photo는 null이다.
    public void Show(HeistManager heist, Texture photo)
    {
        // 두 번 열면 군단이 겹쳐 그려진다.
        if (_panel.activeSelf)
        {
            return;
        }

        _nicknameGroup.SetActive(false);
        _rankingLabel.text = FormatRanking(new List<RankingEntry>());
        _rankingMessageLabel.text = string.Empty;
        _news = new RunNews(heist);
        _briefsLabel.text = NewsText.WriteBriefs(_news);
        _panel.SetActive(true);
        RefreshRecord();
        _newspaper.Open(heist.Ants, heist.Henchmen.Hired, photo);
    }

    private void RefreshRecord()
    {
        // 결산을 펼치기 전에 온 기록은 펼칠 때 채운다.
        if (_news == null)
        {
            return;
        }

        _articleLabel.text = NewsText.WriteArticle(_news, _finisher.Record);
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
        catch (RequestException exception) when (exception.Code == InvalidNicknameCode)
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
            _rankingMessageLabel.text = entries.Count == 0 ? "아직 등록된 기록이 없습니다." : string.Empty;
        }
        catch (OperationCanceledException)
        {
            // 화면이 파괴되어 멈춘 것이므로 더 표시할 곳이 없다.
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"랭킹을 불러오지 못했습니다. {exception.Message}", this);
            _rankingMessageLabel.text = "랭킹을 불러오지 못했습니다.";
        }
    }

    private static string FormatRecord(RunRecord record)
    {
        if (!record.IsRecorded)
        {
            return "시작 시간을 확인할 수 없어 기록되지 않았습니다.";
        }

        string best = record.IsNewBest ? "최고 기록!" : $"최고 기록 {NewsText.FormatSeconds(record.BestSeconds.Value)}";
        return $"클리어 시간 {NewsText.FormatSeconds(record.ClearSeconds.Value)} · {best}";
    }

    // 비어 있는 순위도 번호와 점을 인쇄해, 순위가 늦거나 적어도 신문이 비어 보이지 않게 한다.
    private static string FormatRanking(List<RankingEntry> entries)
    {
        var text = new StringBuilder();

        foreach (RankingEntry entry in entries)
        {
            string mark = entry.IsMine ? "<size=60%>▶</size> " : string.Empty;
            // 이름은 왼쪽, 시간은 오른쪽 끝에 맞추려고 같은 줄에 두 번 적는다.
            text.Append($"<align=left>{mark}{entry.Rank}. {entry.Nickname}<line-height=0>\n");
            text.AppendLine($"<align=right>{NewsText.FormatSeconds(entry.ClearSeconds)}<line-height=84%>");
        }

        for (int rank = entries.Count + 1; rank <= RankingRowCount; rank++)
        {
            text.Append($"<align=left>{rank}.<line-height=0>\n");
            text.AppendLine($"<align=right>{EmptyRow}<line-height=84%>");
        }

        return text.ToString();
    }
}
