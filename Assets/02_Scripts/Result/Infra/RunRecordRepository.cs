using System;
using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// 서버 시계로 판의 시작과 끝을 남기고, 닉네임과 랭킹을 주고받는다.
public class RunRecordRepository
{
    private const string BeginPath = "rpc/begin_run";
    private const string FinishPath = "rpc/finish_run";
    private const string FindNicknamePath = "rpc/my_nickname";
    private const string SetNicknamePath = "rpc/set_nickname";
    private const string RankingPath = "rpc/get_ranking";
    private const string NoArguments = "{}";

    private readonly AuthSession _session;

    public RunRecordRepository(AuthSession session)
    {
        _session = session;
    }

    // 저장된 진행이 없을 때만 부른다. 진행이 남아 있으면 서버가 거절한다.
    public async Awaitable BeginAsync(CancellationToken cancellationToken)
    {
        await _session.PostAsync(new PostRequest(BeginPath, NoArguments), cancellationToken);
    }

    // 서버가 끝 시각과 기록을 남기고 진행을 지운다. 다시 불러도 처음 낸 결과가 온다.
    public async Awaitable<RunRecord> FinishAsync(CancellationToken cancellationToken)
    {
        string json = await _session.PostAsync(new PostRequest(FinishPath, NoArguments), cancellationToken);
        return ParseRecord(json);
    }

    // 아직 정하지 않았으면 null이다.
    public async Awaitable<string> FindNicknameAsync(CancellationToken cancellationToken)
    {
        string json = await _session.PostAsync(new PostRequest(FindNicknamePath, NoArguments), cancellationToken);
        return ParseNickname(json);
    }

    // 이미 정했으면 서버가 바꾸지 않고 있던 닉네임을 돌려준다.
    public async Awaitable<string> SetNicknameAsync(string nickname, CancellationToken cancellationToken)
    {
        string body = JsonConvert.SerializeObject(new { p_nickname = nickname });
        string json = await _session.PostAsync(new PostRequest(SetNicknamePath, body), cancellationToken);
        return ParseNickname(json);
    }

    public async Awaitable<List<RankingEntry>> LoadRankingAsync(CancellationToken cancellationToken)
    {
        string json = await _session.PostAsync(new PostRequest(RankingPath, NoArguments), cancellationToken);
        return ParseRanking(json);
    }

    public static RunRecord ParseRecord(string json)
    {
        try
        {
            var rows = JArray.Parse(json);
            if (rows.Count == 0)
            {
                throw new BrokenDataException("기록 확정 응답에 줄이 없습니다.");
            }

            return new RunRecord((decimal?)rows[0]["clear_seconds"], (decimal?)rows[0]["best_seconds"]);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidCastException
            or FormatException or InvalidOperationException or NullReferenceException)
        {
            throw new BrokenDataException("기록 확정 응답의 형식이 틀립니다.", exception);
        }
    }

    public static string ParseNickname(string json)
    {
        try
        {
            return (string)JToken.Parse(json);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            throw new BrokenDataException("닉네임 응답의 형식이 틀립니다.", exception);
        }
    }

    public static List<RankingEntry> ParseRanking(string json)
    {
        try
        {
            var entries = new List<RankingEntry>();

            foreach (JToken row in JArray.Parse(json))
            {
                entries.Add(new RankingEntry(
                    (int)row["rank"], (string)row["nickname"], (decimal)row["clear_seconds"], (bool)row["is_mine"]));
            }

            return entries;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException
            or NullReferenceException or InvalidCastException or FormatException)
        {
            throw new BrokenDataException("랭킹 응답의 형식이 틀립니다.", exception);
        }
    }
}
