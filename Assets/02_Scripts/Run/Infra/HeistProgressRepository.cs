using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// 새 엔진의 저장 형식을 서버에 남기고 읽고 검사한다.
public class HeistProgressRepository
{
    private const string SavePath = "run_progress?on_conflict=user_id";
    private const string LoadPath = "run_progress?select=progress";
    private const string MergeAndSkipResponse = "resolution=merge-duplicates,return=minimal";

    // 이미 저장된 판이 달을 이 이름으로 적고 있어, 코드 이름과 달라도 그대로 읽고 쓴다.
    private const string SavedMoonName = "Earth";

    // 바꾸기 전에 저장한 판이 있어, 그 자리를 이은 카드를 옛 이름으로 읽고 쓴다.
    private static readonly Dictionary<CardKind, string> s_savedCardNames = new()
    {
        [CardKind.Command] = "Broom",
        [CardKind.Loyalty] = "BigPalm",
        [CardKind.Discipline] = "MoneyWhirl"
    };

    private readonly AuthSession _session;

    public HeistProgressRepository(AuthSession session)
    {
        _session = session;
    }

    // 이어 갈 기록이 없으면 Snapshot이 null이다. 값이 온전하지 않으면 BrokenDataException을 던진다.
    public async Awaitable<(HeistSnapshot Snapshot, int ConfigVersion)> LoadAsync(CancellationToken cancellationToken)
    {
        string json = await _session.GetAsync(LoadPath, cancellationToken);
        return Parse(json);
    }

    // 서버가 받았다는 응답이 와야 끝난다. 실패하면 RequestException을 던진다.
    public async Awaitable SaveAsync(HeistSnapshot snapshot, int configVersion, CancellationToken cancellationToken)
    {
        var body = new
        {
            progress = new JRaw(CreateProgressJson(snapshot, configVersion)),
            updated_at = DateTime.UtcNow,
        };

        var post = new PostRequest(SavePath, JsonConvert.SerializeObject(body), MergeAndSkipResponse);
        await _session.PostAsync(post, cancellationToken);
    }

    // stageIndex는 서버의 판 끝내기 함수가 읽으므로 progress 바로 아래에 둔다.
    public static string CreateProgressJson(HeistSnapshot snapshot, int configVersion)
    {
        var progress = new
        {
            stageIndex = snapshot.StageIndex,
            configVersion,
            heist = new
            {
                balance = snapshot.Balance.Amount,
                groundMoney = snapshot.GroundMoney.Amount,
                debt = snapshot.Debt.Amount,
                safe = new
                {
                    tribute = snapshot.SafeTribute.Amount,
                    interest = snapshot.SafeInterest.Amount,
                },
                unlockedLoot = ToSavedName(snapshot.UnlockedLoot),
                openedSideLoots = snapshot.OpenedSideLoots?.Select(ToSavedName),
                errandLoot = snapshot.ErrandLoot.HasValue ? ToSavedName(snapshot.ErrandLoot.Value) : null,
                owedLoot = snapshot.OwedLoot.HasValue ? ToSavedName(snapshot.OwedLoot.Value) : null,
                isFinished = snapshot.IsFinished,
                liftedLoots = snapshot.LiftedKinds?.Select(ToSavedName),
                placedLoots = snapshot.PlacedCounts?.ToDictionary(pair => ToSavedName(pair.Key), pair => pair.Value),
                purchases = snapshot.CountsByPurchase.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
                ants = snapshot.Ants.Select(ant => new
                {
                    kind = ant.Kind.ToString(),
                    evolution = ant.Evolution.ToString(),
                    isCapo = ant.IsCapo,
                    squad = ant.SquadNumber,
                    carries = ant.CarryCounts,
                }),
                loots = snapshot.Loots.Select(loot => new
                {
                    kind = ToSavedName(loot.Kind),
                    pieces = loot.RemainingPieces,
                    isMarked = loot.IsMarked,
                    isGolden = loot.IsGolden,
                    isTreasure = loot.IsTreasure,
                }),
                market = new
                {
                    counts = snapshot.CountsByItem.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
                    thefts = snapshot.TheftsByLoot.ToDictionary(pair => ToSavedName(pair.Key), pair => pair.Value),
                    ruleOffer = snapshot.RuleOffer?.ToString(),
                },
                cards = snapshot.Cards == null ? null : new
                {
                    barPieces = snapshot.Cards.BarPieces,
                    pickCount = snapshot.Cards.PickCount,
                    owned = snapshot.Cards.Cards.Select(ToSavedName),
                    synergies = snapshot.Cards.Synergies.Select(synergy => synergy.ToString()),
                    offer = snapshot.Cards.Offer.Select(ToSavedName),
                    isRerollUsed = snapshot.Cards.IsRerollUsed,
                },
                henchmen = snapshot.Henchmen?.Select(henchman => henchman.ToString()),
            },
        };

        return JsonConvert.SerializeObject(progress);
    }

    // heist가 없는 옛 형식 기록은 기록 없음으로 읽는다.
    public static (HeistSnapshot Snapshot, int ConfigVersion) Parse(string json)
    {
        try
        {
            JArray rows = ReadRows(json);
            if (rows.Count == 0)
            {
                return default;
            }

            var progress = (JObject)rows[0]["progress"];
            JToken heist = progress["heist"];
            if (heist == null)
            {
                return default;
            }

            int configVersion = (int)progress["configVersion"];
            HeistSnapshot snapshot = ParseSnapshot((int)progress["stageIndex"], heist);
            Validate(snapshot, configVersion);

            return (snapshot, configVersion);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NullReferenceException
            or InvalidCastException or FormatException or InvalidOperationException or OverflowException)
        {
            throw new BrokenDataException("저장된 진행에 빠졌거나 형식이 틀린 값이 있습니다.", exception);
        }
    }

    // 돈이 double을 거치며 달라지지 않도록 소수를 decimal로 읽는다.
    private static JArray ReadRows(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { FloatParseHandling = FloatParseHandling.Decimal };

        return JArray.Load(reader);
    }

    private static HeistSnapshot ParseSnapshot(int stageIndex, JToken heist)
    {
        JToken market = heist["market"];

        return new HeistSnapshot
        {
            StageIndex = stageIndex,
            Balance = new Money((decimal)heist["balance"]),
            GroundMoney = new Money((decimal)heist["groundMoney"]),

            // 외상, 훔친 횟수, 황금은 그 물건이 생기기 전에 저장한 기록에 없다.
            Debt = new Money((decimal?)heist["debt"] ?? 0m),
            // 상납이 생기기 전에 저장한 기록에는 금고가 없다.
            SafeTribute = new Money((decimal?)heist["safe"]?["tribute"] ?? 0m),
            SafeInterest = new Money((decimal?)heist["safe"]?["interest"] ?? 0m),
            UnlockedLoot = ParseLootKind((string)heist["unlockedLoot"]),
            // 특수한 물건이 생기기 전에 저장한 기록에는 없다.
            OpenedSideLoots = heist["openedSideLoots"] is JArray opened
                ? opened.Select(name => ParseLootKind((string)name)).ToArray()
                : Array.Empty<LootKind>(),
            ErrandLoot = ParseOptionalLootKind(heist["errandLoot"]),
            // 첫 하나를 거저 놓기 전에 저장한 기록에는 없다.
            OwedLoot = heist["owedLoot"] is JToken owed ? ParseOptionalLootKind(owed) : null,
            IsFinished = (bool)heist["isFinished"],
            // 박자가 생기기 전에 저장한 기록에는 없다.
            LiftedKinds = heist["liftedLoots"] is JArray lifted
                ? lifted.Select(name => ParseLootKind((string)name)).ToArray()
                : Array.Empty<LootKind>(),
            // 진짜 장물이 생기기 전에 저장한 기록에는 없다.
            PlacedCounts = (heist["placedLoots"] as JObject)?.Properties().ToDictionary(
                property => ParseLootKind(property.Name),
                property => (int)property.Value) ?? new Dictionary<LootKind, int>(),
            CountsByPurchase = ((JObject)heist["purchases"]).Properties().ToDictionary(
                property => ParseName<HeistPurchase>(property.Name),
                property => (int)property.Value),
            Ants = ((JArray)heist["ants"]).Select(ParseAnt).ToArray(),
            Loots = ((JArray)heist["loots"]).Select(ParseLoot).ToArray(),
            CountsByItem = ((JObject)market["counts"]).Properties().ToDictionary(
                property => ParseName<ShopItem>(property.Name),
                property => (int)property.Value),
            TheftsByLoot = ((JObject)market["thefts"])?.Properties().ToDictionary(
                property => ParseLootKind(property.Name),
                property => (int)property.Value) ?? new Dictionary<LootKind, int>(),
            RuleOffer = ParseOptionalName<ShopItem>(market["ruleOffer"]),
            Cards = ParseCards(heist["cards"]),
            // 달 부하가 생기기 전에 저장한 기록에는 없다.
            Henchmen = heist["henchmen"] is JArray henchmen
                ? henchmen.Select(name => ParseName<Henchman>((string)name)).ToArray()
                : Array.Empty<Henchman>()
        };
    }

    // 카드가 생기기 전에 저장한 기록에는 없다.
    private static CardSnapshot ParseCards(JToken cards)
    {
        if (cards == null || cards.Type == JTokenType.Null)
        {
            return new CardSnapshot();
        }

        return new CardSnapshot
        {
            BarPieces = (int)cards["barPieces"],
            PickCount = (int)cards["pickCount"],
            Cards = ((JArray)cards["owned"]).Select(name => ParseCardKind((string)name)).ToArray(),
            Synergies = ((JArray)cards["synergies"]).Select(name => ParseName<SynergyKind>((string)name)).ToArray(),
            Offer = ((JArray)cards["offer"]).Select(name => ParseCardKind((string)name)).ToArray(),
            IsRerollUsed = (bool)cards["isRerollUsed"]
        };
    }

    private static HeistAntSnapshot ParseAnt(JToken ant)
    {
        return new HeistAntSnapshot
        {
            Kind = ParseName<ColonyAntKind>((string)ant["kind"]),
            Evolution = ParseName<AntEvolution>((string)ant["evolution"]),

            // 간부가 생기기 전에 저장한 기록에는 없다.
            IsCapo = (bool?)ant["isCapo"] ?? false,

            // 조가 생기기 전에 저장한 기록에는 없다.
            SquadNumber = (int?)ant["squad"] ?? 0,
            CarryCounts = ((JArray)ant["carries"]).Select(count => (int)count).ToArray()
        };
    }

    private static HeistLootSnapshot ParseLoot(JToken loot)
    {
        return new HeistLootSnapshot
        {
            Kind = ParseLootKind((string)loot["kind"]),
            RemainingPieces = (int)loot["pieces"],

            // 지정이 생기기 전에 저장한 기록에는 없다.
            IsMarked = (bool?)loot["isMarked"] ?? false,
            IsGolden = (bool?)loot["isGolden"] ?? false,
            IsTreasure = (bool?)loot["isTreasure"] ?? false
        };
    }

    // 값이 가격표의 최대를 넘는 것은 거절하지 않는다. 더 사거나 놓지 못할 뿐이다.
    private static void Validate(HeistSnapshot snapshot, int configVersion)
    {
        bool hasUsableStage = snapshot.StageIndex >= 0 && snapshot.StageIndex <= (int)LootKind.Moon
            && (int)snapshot.UnlockedLoot <= snapshot.StageIndex
            && (snapshot.OwedLoot == null || snapshot.OwedLoot <= snapshot.UnlockedLoot)
            && snapshot.OpenedSideLoots.All(kind =>
                SideLoot.IsSide(kind) && SideLoot.GetHome(kind) <= snapshot.UnlockedLoot);
        bool hasUsableAnts = snapshot.Ants.Count > 0 && snapshot.Ants.All(ant =>
            ant.SquadNumber >= 0 && ant.CarryCounts.Count == (int)LootKind.Moon
            && ant.CarryCounts.All(count => count >= 0));
        IEnumerable<int> counts = snapshot.CountsByPurchase.Values
            .Concat(snapshot.CountsByItem.Values).Concat(snapshot.TheftsByLoot.Values)
            .Concat(snapshot.PlacedCounts.Values);
        bool hasUsableCounts = counts.All(count => count >= 0)
            && snapshot.Loots.All(loot => loot.RemainingPieces >= 1)
            && (snapshot.Cards == null || (snapshot.Cards.BarPieces >= 0 && snapshot.Cards.PickCount >= 0));

        if (configVersion < 1 || !hasUsableStage || !hasUsableAnts || !hasUsableCounts)
        {
            throw new BrokenDataException("저장된 진행의 구역, 개미, 횟수, 남은 조각이 맞지 않습니다.");
        }
    }

    private static string ToSavedName(LootKind kind) => kind == LootKind.Moon ? SavedMoonName : kind.ToString();

    private static string ToSavedName(CardKind kind)
    {
        return s_savedCardNames.TryGetValue(kind, out string name) ? name : kind.ToString();
    }

    private static CardKind ParseCardKind(string name)
    {
        foreach (KeyValuePair<CardKind, string> saved in s_savedCardNames)
        {
            if (saved.Value == name)
            {
                return saved.Key;
            }
        }

        return ParseName<CardKind>(name);
    }

    private static LootKind ParseLootKind(string name)
    {
        return name == SavedMoonName ? LootKind.Moon : ParseName<LootKind>(name);
    }

    private static LootKind? ParseOptionalLootKind(JToken token)
    {
        return token?.Type == JTokenType.Null ? null : ParseLootKind((string)token);
    }

    // 값이 비어 있는 것은 받고, 항목 자체가 빠진 것은 거절한다.
    private static T? ParseOptionalName<T>(JToken token) where T : struct, Enum
    {
        return token?.Type == JTokenType.Null ? null : ParseName<T>((string)token);
    }

    // 숫자나 쉼표 목록은 정의되지 않은 값이 될 수 있어 이름만 받는다.
    private static T ParseName<T>(string name) where T : struct, Enum
    {
        if (name == null || !Enum.TryParse(name, out T value) || !Enum.IsDefined(typeof(T), value)
            || value.ToString() != name)
        {
            throw new BrokenDataException($"알 수 없는 값입니다: {name}");
        }

        return value;
    }
}
