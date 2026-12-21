using System;
using UnityEngine;

// 바뀐 진행 상태를 묶어서 서버에 남기고, 서버가 받았다고 알려 준 뒤에만 저장됨으로 본다.
public class ProgressSaver : MonoBehaviour
{
    private const float SaveIntervalSeconds = 5f;

    [SerializeField] private RunDirector _director;

    private ProgressRepository _repository;
    private bool _hasUnsavedChange;
    private bool _isSaving;
    private float _secondsSinceSave;

    public event Action StatusChanged;

    public SaveStatus Status { get; private set; }

    // 보내는 중도 아니고 보낼 변경도 없을 때 참이다. 판 끝을 서버에 알리기 전에 확인한다.
    public bool IsSettled => !_isSaving && !_hasUnsavedChange;

    private void OnEnable()
    {
        _director.BalanceChanged += OnBalanceChanged;
        _director.StageChanged += OnImmediateSaveNeeded;
        _director.MergeCompleted += OnImmediateSaveNeeded;
        _director.RunFinished += OnImmediateSaveNeeded;
    }

    private void Update()
    {
        if (_repository == null || _isSaving || !_hasUnsavedChange)
        {
            return;
        }

        _secondsSinceSave += Time.unscaledDeltaTime;
        if (_secondsSinceSave >= SaveIntervalSeconds)
        {
            SaveAsync();
        }
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= OnBalanceChanged;
        _director.StageChanged -= OnImmediateSaveNeeded;
        _director.MergeCompleted -= OnImmediateSaveNeeded;
        _director.RunFinished -= OnImmediateSaveNeeded;
    }

    public void Begin(ProgressRepository repository)
    {
        _repository = repository;
    }

    // 판이 끝나 서버가 진행을 지운 뒤에 다시 저장하면 끝난 판이 되살아나므로 이후 저장을 막는다.
    public void Stop()
    {
        _repository = null;
    }

    private void OnBalanceChanged()
    {
        _hasUnsavedChange = true;

        // 보내는 중이거나 실패 표시 중이면 그 표시를 지우지 않는다.
        if (!_isSaving && Status != SaveStatus.Failed)
        {
            SetStatus(SaveStatus.Unsaved);
        }
    }

    // 단계 전환과 합성 완료는 주기를 기다리지 않고 다음 프레임에 저장한다. 보내는 중이면 끝난 직후 보낸다.
    private void OnImmediateSaveNeeded()
    {
        OnBalanceChanged();
        _secondsSinceSave = SaveIntervalSeconds;
    }

    private async void SaveAsync()
    {
        _isSaving = true;
        _hasUnsavedChange = false;
        _secondsSinceSave = 0f;
        SetStatus(SaveStatus.Saving);

        try
        {
            await _repository.SaveAsync(_director.CreateSnapshot(), destroyCancellationToken);
            SetStatus(_hasUnsavedChange ? SaveStatus.Unsaved : SaveStatus.Saved);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            // 보낸 내용이 서버에 남았는지 모르므로 어떤 실패든 다시 보낼 대상으로 되돌린다.
            Debug.LogWarning($"진행 저장에 실패했습니다. 다음 주기에 다시 보냅니다. {exception.Message}", this);
            _hasUnsavedChange = true;
            SetStatus(SaveStatus.Failed);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void SetStatus(SaveStatus status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }
}
