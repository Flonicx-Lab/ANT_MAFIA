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

            // 단계 번호가 없는 옛 기록은 1단계(번호 0)로 읽는다.
            int stageIndex = (int?)progress["stageIndex"] ?? 0;
            bool hasUsableSquads = squads.Count > 0 && squads.All(squad => squad.Id > 0)
                && squads.Select(squad => squad.Id).Distinct().Count() == squads.Count;
            if (!hasUsableSquads || hireCount < squads.Count || stageIndex < 0)
            {
                throw new InvalidDataException("저장된 진행의 개미 조, 영입 횟수, 단계 번호가 맞지 않습니다.");
            }

            // 방침 기록이 없는 옛 기록은 기본 방침인 균형으로 읽는다.
            SegmentReward segments = ParseSegments(progress["segments"], stageIndex);
            segments.SetPolicy(ParseName<HirePolicy>((string)progress["policy"] ?? nameof(HirePolicy.Balance)));

            // 결산 값 기록이 없는 옛 기록은 0으로 읽는다. 최대 군단 규모는 Organization이 지금 조 수로 올린다.
            int peakSquadCount = (int?)progress["peakSquadCount"] ?? 0;
            int maturityCount = (int?)progress["maturityCount"] ?? 0;
            if (peakSquadCount < 0 || maturityCount < 0)
            {
                throw new InvalidDataException("저장된 최대 군단 규모나 성숙 횟수가 음수입니다.");
            }

            return new ProgressSnapshot(
                new Money((decimal)progress["balance"]),
                new Money((decimal)progress["revenue"]),
                hireCount,
                squads,
                stageIndex,
                ParseCards(progress["cards"]),

                // 강화 기록이 없는 옛 기록은 강화를 사지 않은 상태로 읽는다. 단계 범위는 Organization이 확인한다.
                (int?)progress["commandPowerLevel"] ?? CommandLevels.StartingPowerLevel,
                (int?)progress["commandRangeLevel"] ?? CommandLevels.StartingRangeLevel,
                segments,
                peakSquadCount,
                maturityCount,

                // 끝난 판 기록이 없는 옛 기록은 진행 중으로 읽는다. 단계와 맞는지는 Organization이 확인한다.
                (bool?)progress["isCleared"] ?? false);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NullReferenceException
            or InvalidCastException or FormatException)
        {
            throw new InvalidDataException("저장된 진행에 빠졌거나 형식이 틀린 값이 있습니다.", exception);
        }
    }

    // 카드 기록이 없는 옛 저장은 카드 없음으로 읽는다. 같은 능력이 두 번 있으면 온전하지 않은 기록이다.
    private static List<Card> ParseCards(JToken token)
    {
        var cards = new List<Card>();

        if (token == null || token.Type == JTokenType.Null)
        {
            return cards;
        }

        foreach (JToken card in token)
        {
            cards.Add(new Card(
                ParseName<CardAbility>((string)card["ability"]),
                ParseName<AntGrade>((string)card["grade"])));
        }

        if (cards.Select(card => card.Ability).Distinct().Count() != cards.Count)
        {
            throw new InvalidDataException("저장된 카드의 능력이 겹칩니다.");
        }

        return cards;
    }

    // 구간 기록이 없는 옛 저장은 시작 전으로 읽는다. 그 단계의 구간 수보다 많이 넘었으면 온전하지 않은 기록이다.
    // 작전 기록이 없는 옛 저장은 0번으로 읽는다. 열린 횟수보다 많이 골랐으면 온전하지 않은 기록이다.
    private static SegmentReward ParseSegments(JToken token, int stageIndex)
    {
        if (token == null || token.Type == JTokenType.Null)
        {
            return new SegmentReward();
        }

        int segmentCount = SegmentReward.CountSegments(stageIndex);

        if (token.Type != JTokenType.Object || segmentCount == 0)
        {
            throw new InvalidDataException("저장된 구간 진행의 형식이나 단계가 맞지 않습니다.");
        }

        decimal startStrength = (decimal)token["startStrength"];
        int profitCount = (int)token["profitCount"];
        int breakthroughCount = (int)token["breakthroughCount"];
        int contractCount = (int?)token["contractCount"] ?? 0;
        int mobilizationCount = (int?)token["mobilizationCount"] ?? 0;
        bool isUsable = startStrength >= 0m && profitCount >= 0 && breakthroughCount >= 0
            && profitCount + breakthroughCount <= segmentCount && contractCount >= 0 && mobilizationCount >= 0;

        if (!isUsable)
        {
            throw new InvalidDataException("저장된 구간 진행의 근력이나 효과 횟수가 맞지 않습니다.");
        }

        var segments = new SegmentReward(startStrength, profitCount, breakthroughCount);
        IEnumerable<EarthOperation> operations = Enumerable.Repeat(EarthOperation.SpecialContract, contractCount)
            .Concat(Enumerable.Repeat(EarthOperation.TotalMobilization, mobilizationCount));

        // 도메인의 작전 규칙으로 하나씩 다시 골라, 열린 횟수와 단계 검사를 도메인 한 곳에 둔다.
        foreach (EarthOperation operation in operations)
        {
            if (segments.Operate(stageIndex, operation) != CommandFailure.None)
            {
                throw new InvalidDataException("저장된 작전 횟수가 그 단계에서 열린 횟수를 넘습니다.");
            }
        }

        return segments;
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
            progress = new JRaw(CreateProgressJson(snapshot)),
            updated_at = DateTime.UtcNow,
        };

        await _session.PostAsync(SavePath, JsonConvert.SerializeObject(body), MergeAndSkipResponse, cancellationToken);
    }

    // 저장하는 값을 네트워크 없이 확인할 수 있도록 따로 만든다.
    public static string CreateProgressJson(ProgressSnapshot snapshot)
    {
        var progress = new
        {
            balance = snapshot.Balance.Amount,
            revenue = snapshot.Revenue.Amount,
            hireCount = snapshot.HireCount,
            stageIndex = snapshot.StageIndex,
            commandPowerLevel = snapshot.CommandPowerLevel,
            commandRangeLevel = snapshot.CommandRangeLevel,
            peakSquadCount = snapshot.PeakSquadCount,
            maturityCount = snapshot.MaturityCount,
            isCleared = snapshot.IsCleared,
            policy = snapshot.Segments.Policy.ToString(),
            segments = snapshot.Segments.IsStarted
                ? new
                {
                    startStrength = snapshot.Segments.StartStrength,
                    profitCount = snapshot.Segments.ProfitCount,
                    breakthroughCount = snapshot.Segments.BreakthroughCount,
                    contractCount = snapshot.Segments.ContractCount,
                    mobilizationCount = snapshot.Segments.MobilizationCount,
                }
                : null,
            cards = snapshot.Cards.Select(card => new
            {
                ability = card.Ability.ToString(),
                grade = card.Grade.ToString(),
            }),
            squads = snapshot.Squads.Select(squad => new
            {
                id = squad.Id,
                kind = squad.Kind.ToString(),
                grade = squad.Grade.ToString(),
            }),
        };

        return JsonConvert.SerializeObject(progress);
    }
}
