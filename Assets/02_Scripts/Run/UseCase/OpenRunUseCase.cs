using System.Threading;
using UnityEngine;

// 저장과 가격표를 읽어 이어 갈 판이나 새 판을 만들고, 기록과 저장을 서버에 잇는다.
public class OpenRunUseCase
{
    private readonly GameConfigRepository _configRepository;
    private readonly HeistProgressRepository _progressRepository;
    private readonly RunRecordRepository _recordRepository;

    private HeistSnapshot _snapshot;
    private int _snapshotVersion;
    private GameConfig _config;

    public OpenRunUseCase(AccountManager account)
    {
        _configRepository = new GameConfigRepository(account.Session);
        _progressRepository = new HeistProgressRepository(account.Session);
        _recordRepository = new RunRecordRepository(account.Session);
    }

    // 저장을 읽은 뒤에만 맞다.
    public bool IsNewRun => _snapshot == null;

    public HeistPriceTable Prices => _config.HeistPrices;

    public async Awaitable LoadProgressAsync(CancellationToken cancellationToken)
    {
        (_snapshot, _snapshotVersion) = await _progressRepository.LoadAsync(cancellationToken);
    }

    // 이어 가는 판은 시작할 때의 가격표를 그대로 쓴다.
    public async Awaitable LoadPricesAsync(CancellationToken cancellationToken)
    {
        _config = IsNewRun
            ? await _configRepository.LoadLatestAsync(cancellationToken)
            : await _configRepository.LoadAsync(_snapshotVersion, cancellationToken);
    }

    public async Awaitable StartClockAsync(CancellationToken cancellationToken)
    {
        if (IsNewRun)
        {
            await _recordRepository.BeginAsync(cancellationToken);
        }
    }

    public HeistManager Open()
    {
        System.Random random = new();
        return IsNewRun
            ? new HeistManager(Prices, random)
            : HeistManager.Restore(Prices, random, _snapshot);
    }

    public void StartRecord(RecordManager record) => record.Begin(_recordRepository);

    public void StartSaving(SaveManager saver, HeistManager heist)
    {
        saver.Begin(_progressRepository, heist, _config.Version);
    }
}
