using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

// 서버 시계로 이번 판의 기록을 확정하고, 순위와 닉네임을 주고받는다.
public class RecordManager : MonoBehaviour
{
    private RunRecordRepository _repository;

    public event Action StatusChanged;

    public FinishStatus Status { get; private set; }

    // 확정되기 전에는 null이다.
    public RunRecord Record { get; private set; }

    internal void Begin(RunRecordRepository repository)
    {
        _repository = repository;
    }

    // 서버는 마지막 단계까지 저장된 진행에만 기록을 남긴다.
    // 마지막 저장이 서버에 남고 저장이 멈춘 뒤에 불러야 한다. 먼저 부르면 거절되고, 늦은 저장이 끝난 판을 덮는다.
    public void Finish()
    {
        // 로그인 없이 연 판은 남길 곳이 없다.
        if (Status != FinishStatus.None || _repository == null)
        {
            return;
        }

        FinishAsync();
    }

    // 서버는 같은 판의 끝을 다시 받아도 처음 낸 결과를 돌려주므로, 응답을 못 받은 요청도 그대로 다시 보낸다.
    public void Retry()
    {
        if (Status != FinishStatus.Failed)
        {
            return;
        }

        FinishAsync();
    }

    // 닉네임이 없으면 null이다.
    public Awaitable<string> FindNicknameAsync(CancellationToken cancellationToken)
    {
        return _repository.FindNicknameAsync(cancellationToken);
    }

    public Awaitable<string> SetNicknameAsync(string nickname, CancellationToken cancellationToken)
    {
        return _repository.SetNicknameAsync(nickname, cancellationToken);
    }

    public Awaitable<List<RankingEntry>> LoadRankingAsync(CancellationToken cancellationToken)
    {
        return _repository.LoadRankingAsync(cancellationToken);
    }

    private async void FinishAsync()
    {
        SetStatus(FinishStatus.Sending);

        try
        {
            Record = await _repository.FinishAsync(destroyCancellationToken);
            SetStatus(FinishStatus.Finished);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"판 끝을 서버에 알리지 못했습니다. 다시 보내기를 누르세요. {exception.Message}", this);
            SetStatus(FinishStatus.Failed);
        }
    }

    private void SetStatus(FinishStatus status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }
}
