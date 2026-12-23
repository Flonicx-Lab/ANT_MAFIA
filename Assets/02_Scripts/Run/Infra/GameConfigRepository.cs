using System.IO;
using System.Threading;
using UnityEngine;

// 서버에서 기획표를 가져온다.
public class GameConfigRepository
{
    private const string ConfigPath = "game_config?select=version,hire:balance->hire,stages:balance->stages,"
        + "ants:balance->ants,grades:balance->grades,upgradePriceMultipliers:balance->upgradePriceMultipliers,"
        + "heist:balance->heist";
    private const string LatestFilter = "&order=version.desc&limit=1";
    private const string VersionFilter = "&version=eq.";

    private readonly AuthSession _session;

    public GameConfigRepository(AuthSession session)
    {
        _session = session;
    }

    public async Awaitable<GameConfig> LoadLatestAsync(CancellationToken cancellationToken)
    {
        string json = await _session.GetAsync(ConfigPath + LatestFilter, cancellationToken);
        return GameConfig.Parse(json);
    }

    // 하던 판의 가격표를 받는다. 그 버전이 없거나 지금 게임이 읽을 수 없으면 최신을 받는다.
    public async Awaitable<GameConfig> LoadAsync(int version, CancellationToken cancellationToken)
    {
        string json = await _session.GetAsync(ConfigPath + VersionFilter + version, cancellationToken);

        try
        {
            return GameConfig.Parse(json);
        }
        catch (InvalidDataException)
        {
            return await LoadLatestAsync(cancellationToken);
        }
    }
}
