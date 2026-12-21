using System;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using UnityEngine;

// 서버에 한 판의 진행 상태를 남긴다.
public class ProgressRepository
{
    private const string SavePath = "run_progress?on_conflict=user_id";
    private const string MergeAndSkipResponse = "resolution=merge-duplicates,return=minimal";

    private readonly AuthSession _session;

    public ProgressRepository(AuthSession session)
    {
        _session = session;
    }

    // 서버가 받았다는 응답이 와야 끝난다. 실패하면 ServerException을 던진다.
    public async Awaitable SaveAsync(ProgressSnapshot snapshot, CancellationToken cancellationToken)
    {
        var body = new
        {
            progress = new
            {
                balance = snapshot.Balance.Amount,
                revenue = snapshot.Revenue.Amount,
                hireCount = snapshot.HireCount,
                squads = snapshot.Squads.Select(squad => new
                {
                    id = squad.Id,
                    kind = squad.Kind.ToString(),
                    grade = squad.Grade.ToString(),
                }),
            },
            updated_at = DateTime.UtcNow,
        };

        await _session.PostAsync(SavePath, JsonConvert.SerializeObject(body), MergeAndSkipResponse, cancellationToken);
    }
}
