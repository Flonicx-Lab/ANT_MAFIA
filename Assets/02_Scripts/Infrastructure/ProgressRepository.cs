using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// 서버에 한 판의 진행 상태를 남긴다.
public class ProgressRepository
{
    private const string SavePath = "run_progress?on_conflict=user_id";
    private const string LoadPath = "run_progress?select=progress";
    private const string MergeAndSkipResponse = "resolution=merge-duplicates,return=minimal";

    private readonly AuthSession _session;

    public ProgressRepository(AuthSession session)
    {
        _session = session;
    }

    // 저장된 진행이 없으면 null이다. 값이 온전하지 않으면 InvalidDataException을 던진다.
    public async Awaitable<ProgressSnapshot> LoadAsync(CancellationToken cancellationToken)
    {
        string json = await _session.GetAsync(LoadPath, cancellationToken);
        return Parse(json);
    }

    public static ProgressSnapshot Parse(string json)
    {
        try
        {
            var rows = JArray.Parse(json);
            if (rows.Count == 0)
            {
                return null;
            }

            JToken progress = rows[0]["progress"];
            var squads = new List<Squad>();
            foreach (JToken squad in progress["squads"])
            {
                squads.Add(new Squad(
                    (int)squad["id"],
                    Enum.Parse<AntKind>((string)squad["kind"]),
                    Enum.Parse<AntGrade>((string)squad["grade"])));
            }

            if (squads.Count == 0)
            {
                throw new InvalidDataException("저장된 진행에 개미 조가 없습니다.");
            }

            return new ProgressSnapshot(
                new Money((decimal)progress["balance"]),
                new Money((decimal)progress["revenue"]),
                (int)progress["hireCount"],
                squads);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NullReferenceException
            or InvalidCastException or FormatException)
        {
            throw new InvalidDataException("저장된 진행에 빠졌거나 형식이 틀린 값이 있습니다.", exception);
        }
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
