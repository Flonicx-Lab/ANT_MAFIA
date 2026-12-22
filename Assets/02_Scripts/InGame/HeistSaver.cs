using System;
using UnityEngine;

// 새 놀이 화면의 판이 바뀐 것을 알아채 서버에 보내고, 저장 상태를 알린다.
public class HeistSaver : MonoBehaviour
{
    private const float RetryIntervalSeconds = 5f;

    private HeistProgressRepository _repository;
    private HeistGame _game;
    private int _configVersion;
    private (decimal, decimal, decimal, int, int, int, LootKind?, bool, int, int, int) _seenState;
    private bool _hasUnsavedChange;
    private bool _isSaving;
    private float _secondsSinceFailure;

    public event Action StatusChanged;

    // 끝난 판이 서버에 남았다. 이 뒤로는 저장하지 않는다.
    public event Action FinishedRunSaved;

    public SaveStatus Status { get; private set; }

    // 서버가 지금 판을 다 받았다. 저장하지 않는 판도 참이다.
    public bool IsSettled => _game == null || (!_isSaving && !_hasUnsavedChange);

    // 판을 넘겨받기 전에는 저장하지 않는다. 로그인 없이 연 판이 이렇다.
    private void Update()
    {
        if (_game == null || _isSaving || !_hasUnsavedChange)
        {
            return;
        }

        // 실패 중에는 간격을 지킨다. 연결이 끊긴 동안 매 프레임 다시 보내지 않기 위해서다.
        if (Status == SaveStatus.Failed)
        {
            _secondsSinceFailure += Time.unscaledDeltaTime;

            if (_secondsSinceFailure < RetryIntervalSeconds)
            {
                return;
            }
        }

        SaveAsync();
    }

    // 그 프레임의 계산과 구매가 끝난 뒤에 살피므로, 다음 프레임의 Update가 보낸다.
    private void LateUpdate()
    {
        if (_game == null)
        {
            return;
        }

        (decimal, decimal, decimal, int, int, int, LootKind?, bool, int, int, int) state = ReadState();

        if (state != _seenState)
        {
            _seenState = state;
            _hasUnsavedChange = true;
        }
    }

    public void Begin(HeistProgressRepository repository, HeistGame game, int configVersion)
    {
        _repository = repository;
        _game = game;
        _configVersion = configVersion;
        _seenState = ReadState();
    }

    private (decimal, decimal, decimal, int, int, int, LootKind?, bool, int, int, int) ReadState()
    {
        return (_game.Balance.Amount, _game.GroundMoney.Amount, _game.Safe.Amount.Amount, _game.StageIndex,
            _game.Loots.Count, CountMarkedLoots(), _game.ErrandLoot, _game.IsFinished, ReadEquipment(),
            _game.Cards.Deck.Revision, _game.Capos.Count);
    }

    // 장비를 옮기는 데는 돈이 들지 않아 따로 살핀다. 유형마다 한 자리를 쓴다.
    private int ReadEquipment()
    {
        int code = 0;

        for (ColonyAntKind kind = ColonyAntKind.Worker; kind <= ColonyAntKind.Winged; kind++)
        {
            ShopItem? item = _game.Market.FindEquipment(kind);
            code = (code * 10) + (item.HasValue ? (int)item.Value + 1 : 0);
        }

        return code;
    }

    private int CountMarkedLoots()
    {
        int count = 0;

        foreach (Loot loot in _game.Loots)
        {
            count += loot.IsMarked ? 1 : 0;
        }

        return count;
    }

    // 보내는 중에 또 바뀌면 응답 뒤에 최신 상태를 한 번만 보낸다.
    private async void SaveAsync()
    {
        _isSaving = true;
        _hasUnsavedChange = false;
        _secondsSinceFailure = 0f;
        SetStatus(SaveStatus.Saving);

        try
        {
            HeistSnapshot snapshot = _game.CreateSnapshot();
            await _repository.SaveAsync(snapshot, _configVersion, destroyCancellationToken);
            SetStatus(SaveStatus.Saved);

            if (snapshot.IsFinished)
            {
                _game = null;
                FinishedRunSaved?.Invoke();
            }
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
