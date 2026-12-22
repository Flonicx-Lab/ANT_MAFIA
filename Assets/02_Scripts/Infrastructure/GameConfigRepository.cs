using System.Threading;
using UnityEngine;

// 서버에서 기획표를 가져온다.
public class GameConfigRepository
{
    private const string LatestConfigPath = "game_config?select=version,hire:balance->hire,stages:balance->stages,"
        + "ants:balance->ants,grades:balance->grades,upgradePriceMultipliers:balance->upgradePriceMultipliers,"
        + "heist:balance->heist&order=version.desc&limit=1";

    private readonly AuthSession _session;

    public GameConfigRepository(AuthSession session)
    {
        _session = session;
    }

    public async Awaitable<GameConfig> LoadLatestAsync(CancellationToken cancellationToken)
    {
        string json = await _session.GetAsync(LatestConfigPath, cancellationToken);
        return GameConfig.Parse(json);
    }
}
