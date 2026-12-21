using System;
using UnityEngine;

// 판이 끝나면 마지막 진행이 서버에 남은 뒤 저장을 멈추고, 서버 시계로 이번 판의 기록을 확정한다.
public class RunFinisher : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private ProgressSaver _saver;

    private RunRecordRepository _repository;

    public event Action StatusChanged;

    public FinishStatus Status { get; private set; }

    // 확정되기 전에는 null이다.
    public RunRecord Record { get; private set; }

    private void OnEnable()
    {
        _director.RunFinished += OnRunFinished;
    }

    private void OnDisable()
    {
        _director.RunFinished -= OnRunFinished;
    }

    public void Begin(RunRecordRepository repository)
    {
        _repository = repository;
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

    private void OnRunFinished()
    {
        FinishAsync();
    }

    private async void FinishAsync()
    {
        SetStatus(FinishStatus.Sending);

        try
        {
            // 서버는 마지막 단계까지 저장된 진행에만 기록을 남긴다. 저장 실패는 ProgressSaver가 주기마다 다시 보낸다.
            // 다시 보낼 때는 이미 닫혀 있어 기다리지 않는다.
            if (!_saver.IsClosed)
            {
                _saver.Close();
            }

            while (!_saver.IsClosed)
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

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
