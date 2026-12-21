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
                    ParseName<AntKind>((string)squad["kind"]),
                    ParseName<AntGrade>((string)squad["grade"])));
            }

            int hireCount = (int)progress["hireCount"];
            bool hasUsableSquads = squads.Count > 0 && squads.All(squad => squad.Id > 0)
                && squads.Select(squad => squad.Id).Distinct().Count() == squads.Count;
            if (!hasUsableSquads || hireCount < squads.Count)
            {
                throw new InvalidDataException("저장된 진행의 개미 조나 영입 횟수가 맞지 않습니다.");
            }

            return new ProgressSnapshot(
                new Money((decimal)progress["balance"]),
                new Money((decimal)progress["revenue"]),
                hireCount,
                squads);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NullReferenceException
            or InvalidCastException or FormatException)
        {
            throw new InvalidDataException("저장된 진행에 빠졌거나 형식이 틀린 값이 있습니다.", exception);
        }
    }

    // 숫자나 쉼표 목록은 정의되지 않은 값이 될 수 있어 이름만 받는다.
    private static T ParseName<T>(string name) where T : struct, Enum
    {
        if (name == null || !Enum.TryParse(name, out T value) || !Enum.IsDefined(typeof(T), value) || value.ToString() != name)
        {
            throw new InvalidDataException($"알 수 없는 값입니다: {name}");
        }

        return value;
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
