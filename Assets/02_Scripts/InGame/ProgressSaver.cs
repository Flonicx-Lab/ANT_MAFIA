using System;
using UnityEngine;

// 진행 상태가 바뀔 때마다 서버에 남기고, 서버가 받았다고 알려 준 뒤에만 저장됨으로 본다.
public class ProgressSaver : MonoBehaviour
{
    private const float RetryIntervalSeconds = 5f;

    [SerializeField] private RunDirector _director;

    private ProgressRepository _repository;
    private bool _hasUnsavedChange;
    private bool _isSaving;
    private float _secondsSinceSave;
    private bool _isClosing;

    public event Action StatusChanged;

    public SaveStatus Status { get; private set; }

    // 마지막 저장이 서버에 남고 저장을 멈췄으면 참이다. 판 끝을 서버에 알리기 전에 확인한다.
    public bool IsClosed { get; private set; }

    private void OnEnable()
    {
        _director.BalanceChanged += OnProgressChanged;
        _director.StageChanged += OnProgressChanged;
        _director.MergeCompleted += OnProgressChanged;
        _director.CardOfferChanged += OnProgressChanged;
    }

    private void Update()
    {
        if (_repository == null || _isSaving || !_hasUnsavedChange)
        {
            return;
        }

        _secondsSinceSave += Time.unscaledDeltaTime;
        if (_secondsSinceSave >= RetryIntervalSeconds)
        {
            SaveAsync();
        }
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= OnProgressChanged;
        _director.StageChanged -= OnProgressChanged;
        _director.MergeCompleted -= OnProgressChanged;
        _director.CardOfferChanged -= OnProgressChanged;
    }

    public void Begin(ProgressRepository repository)
    {
        _repository = repository;
    }

    // 끝난 판을 바로 한 번 더 저장하고, 서버가 받으면 이후 저장을 막는다.
    // 서버가 진행을 지운 뒤에 다시 저장하면 끝난 판이 되살아나기 때문이다.
    public void Close()
    {
        _isClosing = true;
        OnProgressChanged();
        _secondsSinceSave = RetryIntervalSeconds;
    }

    // 다음 프레임에 저장한다. 보내는 중이면 응답이 온 다음 프레임에 최신 상태를 한 번만 보낸다.
    private void OnProgressChanged()
    {
        _hasUnsavedChange = true;

        // 실패 중에는 재시도 간격을 지킨다. 연결이 끊긴 동안 매 프레임 다시 보내지 않기 위해서다.
        if (Status == SaveStatus.Failed)
        {
            return;
        }

        _secondsSinceSave = RetryIntervalSeconds;

        // 보내는 중이면 그 표시를 지우지 않는다.
        if (!_isSaving)
        {
            SetStatus(SaveStatus.Unsaved);
        }
    }

    private async void SaveAsync()
    {
        // 닫기 전에 보낸 저장은 끝난 상태를 담지 않았을 수 있으므로 닫은 뒤 시작한 저장만 마지막 저장으로 본다.
        bool isClosingSave = _isClosing;
        _isSaving = true;
        _hasUnsavedChange = false;
        _secondsSinceSave = 0f;
        SetStatus(SaveStatus.Saving);

        try
        {
            await _repository.SaveAsync(_director.CreateSnapshot(), destroyCancellationToken);
            if (isClosingSave)
            {
                _repository = null;
                IsClosed = true;
            }

            SetStatus(_hasUnsavedChange ? SaveStatus.Unsaved : SaveStatus.Saved);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            // 보낸 내용이 서버에 남았는지 모르므로 어떤 실패든 다시 보낼 대상으로 되돌린다.
            Debug.LogWarning($"진행 저장에 실패했습니다. 5초 뒤 다시 보냅니다. {exception.Message}", this);
            _hasUnsavedChange = true;
            _secondsSinceSave = 0f;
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
