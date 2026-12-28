using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

// 한 판 동안 바뀌지 않는 서버 기획표를 담고 게임 규칙으로 옮긴다.
public class GameConfig
{
    private const int StageCount = 5;
    private const int LootCount = 5;
    private const int SideLootCount = 4;
    private const int PurchaseCount = 12;
    private const int TrainingCount = 4;
    private const int ShopItemCount = 10;

    // 게임이 서버 값보다 먼저 올라가도 열리게, 없으면 HeistTuning에 적힌 값을 쓰는 항목이다.
    private static readonly HashSet<string> s_optionalNames = new()
    {
        nameof(HeistTuning.CapoFirstCost), nameof(HeistTuning.CapoCostGrowth), nameof(HeistTuning.CapoCrewPaceRatio),
        nameof(HeistTuning.CollectorKeepUpRatio), nameof(HeistTuning.CollectorKeepUpPerLevel),
        nameof(HeistTuning.CommandPeriodSeconds), nameof(HeistTuning.CommandSeconds),
        nameof(HeistTuning.CommandBiteRatio), nameof(HeistTuning.LoyaltyFightRatio),
        nameof(HeistTuning.FirstAidTimeRatio), nameof(HeistTuning.BackDealTollRatio),
        nameof(HeistTuning.HoneyMealSpeedRatio)
    };

    private static readonly JsonSerializerSettings s_settings = new JsonSerializerSettings
    {
        ContractResolver = new RequiredDomainResolver()
    };

    [JsonProperty("version", Required = Required.Always)]
    public int Version { get; private set; }

    [JsonProperty("stages", Required = Required.Always)]
    public IReadOnlyList<Stage> Stages { get; private set; }

    public HeistPriceTable HeistPrices { get; private set; }

    [JsonProperty("heist", Required = Required.Always)]
    private HeistValues Heist { get; set; }

    // 서버 응답은 최신 버전 한 행만 든 배열이다. 값이 하나라도 빠지거나 0 이하면 BrokenDataException을 던진다.
    public static GameConfig Parse(string json)
    {
        GameConfig[] configs;
        try
        {
            configs = JsonConvert.DeserializeObject<GameConfig[]>(json, s_settings);
        }
        catch (JsonException exception)
        {
            throw new BrokenDataException("기획표에 빠졌거나 형식이 틀린 값이 있습니다.", exception);
        }

        if (configs == null || configs.Length != 1)
        {
            throw new BrokenDataException("서버에 기획표가 없습니다.");
        }

        configs[0].Validate();
        configs[0].ValidateHeist();
        configs[0].HeistPrices = configs[0].CreateHeistPrices();
        return configs[0];
    }

    private void Validate()
    {
        if (Stages == null || Stages.Count != StageCount)
        {
            throw new BrokenDataException("기획표의 단계 수가 게임과 다릅니다.");
        }

        if (Version <= 0)
        {
            throw new BrokenDataException("기획표에 0 이하의 값이 있습니다.");
        }
    }

    private void ValidateHeist()
    {
        bool hasAllRows = Heist.Loots.Length == LootCount && Heist.SideLoots.Length == SideLootCount
            && Heist.ShopItems.Length == ShopItemCount
            && Heist.Purchases.Count == PurchaseCount && Heist.Trainings.Count == TrainingCount
            && Enum.GetValues(typeof(HeistPurchase)).Cast<HeistPurchase>()
                .All(purchase => FindRows(purchase).ContainsKey(purchase))
            && Enum.GetValues(typeof(ShopItem)).Cast<ShopItem>()
                .All(item => Heist.ShopItems.Any(spec => spec != null && spec.Item == item));
        if (!hasAllRows || Heist.Loots.Concat(Heist.SideLoots).Any(loot => loot == null)
            || Heist.Purchases.Concat(Heist.Trainings).Any(pair => pair.Value == null))
        {
            throw new BrokenDataException("기획표의 새 항목 수가 게임과 다릅니다.");
        }

        if (ListPositiveHeistNumbers().Any(number => number <= 0))
        {
            throw new BrokenDataException("기획표의 새 값에 0 이하의 값이 있습니다.");
        }

        // 처음 구역, 처음 장물, 마지막 장물(달)은 내지 않는 값이 있어 0을 받는다.
        decimal[] freeCosts =
        {
            Stages[0].ExpandCost, Heist.Loots[0].OpenCost, Heist.Loots[0].PlaceCost, Heist.Loots[LootCount - 1].PlaceCost
        };
        bool hasUnknownStage = Heist.Purchases.Concat(Heist.Trainings).Select(pair => pair.Value.StageIndex)
            .Concat(Heist.ShopItems.Select(spec => spec.StageIndex))
            .Any(stageIndex => stageIndex < 0 || stageIndex >= StageCount);
        // 구멍을 막지 않는 장물(달)이 있어 0을 받는다.
        bool hasNegativeBlock = Heist.Loots.Concat(Heist.SideLoots).Any(loot => loot.HoleBlockSeconds < 0);
        bool hasErrandGap = Heist.Tuning.ErrandRestSeconds.Length < Heist.Purchases[HeistPurchase.Errand].MaxCount;
        bool hasCollectorGap = Heist.Tuning.CollectorPiecesPerSecondByCount.Length
            < Heist.Purchases[HeistPurchase.Collector].MaxCount;
        if (hasErrandGap || hasCollectorGap || freeCosts.Any(cost => cost < 0) || hasUnknownStage || hasNegativeBlock)
        {
            throw new BrokenDataException("기획표의 새 값이 범위를 벗어났습니다.");
        }
    }

    private Dictionary<HeistPurchase, PurchaseSpec> FindRows(HeistPurchase purchase)
    {
        return CrewLevels.FindTrainee(purchase) == null ? Heist.Purchases : Heist.Trainings;
    }

    private IEnumerable<double> ListPositiveHeistNumbers()
    {
        IEnumerable<double> stageNumbers = Stages
            .SelectMany(stage => new[] { stage.Cells, stage.WalkSeconds })
            .Concat(Stages.Skip(1).SelectMany(stage => new[] { (double)stage.ExpandCost, stage.OwnerStrength }));
        IEnumerable<double> lootNumbers = Heist.Loots.Concat(Heist.SideLoots)
            .SelectMany(loot => new[]
            {
                loot.Cells, loot.Pieces, (double)loot.PiecePrice, loot.BiteSeconds, loot.BiteSpots,
                loot.LiftWeightRatio, loot.PieceWeightRatio
            })
            .Concat(Heist.Loots.Skip(1).Select(loot => (double)loot.OpenCost))
            .Concat(Heist.Loots.Skip(1).Take(LootCount - 2).Select(loot => (double)loot.PlaceCost))
            .Concat(Heist.SideLoots.SelectMany(loot => new[] { (double)loot.OpenCost, (double)loot.PlaceCost }));
        IEnumerable<double> purchaseNumbers = Heist.Purchases.Concat(Heist.Trainings).Select(pair => pair.Value)
            .SelectMany(spec => new[]
            {
                (double)spec.FirstCost, (double)spec.CostGrowth, spec.MaxCount, spec.CountPerStage
            });
        IEnumerable<double> shopNumbers = Heist.ShopItems
            .SelectMany(spec => new[] { (double)spec.FirstCost, (double)spec.CostGrowth, spec.MaxCount });
        IEnumerable<double> tuningNumbers = typeof(HeistTuning).GetProperties()
            .Select(property => property.GetValue(Heist.Tuning))
            .SelectMany(number => number is double[] steps ? steps : new[] { Convert.ToDouble(number) });
        IEnumerable<double> henchmanNumbers = typeof(HenchmanTuning).GetProperties()
            .Select(property => Convert.ToDouble(property.GetValue(Heist.Henchmen)));

        return stageNumbers.Concat(lootNumbers).Concat(purchaseNumbers).Concat(shopNumbers).Concat(tuningNumbers)
            .Concat(henchmanNumbers);
    }

    private HeistPriceTable CreateHeistPrices()
    {
        return new HeistPriceTable
        {
            Stages = Stages
                .Select(stage => new StageSpec
                {
                    ExpandCost = stage.ExpandCost,
                    OwnerStrength = stage.OwnerStrength,
                    Cells = stage.Cells,
                    WalkSeconds = stage.WalkSeconds
                })
                .ToArray(),
            Loots = Heist.Loots.Concat(Heist.SideLoots).ToArray(),
            Purchases = Heist.Purchases.Concat(Heist.Trainings).ToDictionary(pair => pair.Key, pair => pair.Value),
            ShopItems = Heist.ShopItems,
            Tuning = Heist.Tuning,
            Henchmen = Heist.Henchmen
        };
    }

    // 구역 하나의 값을 담는다.
    public class Stage
    {
        // 마지막 장물은 달이지만 서버 가격표에 올라간 id는 earth 그대로다.
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty("expandCost", Required = Required.Always)]
        public decimal ExpandCost { get; private set; }

        // 서버의 칸 이름은 잃는 개미 수였을 때 그대로다.
        [JsonProperty("seizeAntCount", Required = Required.Always)]
        public int OwnerStrength { get; private set; }

        [JsonProperty("cells", Required = Required.Always)]
        public int Cells { get; private set; }

        [JsonProperty("walkSeconds", Required = Required.Always)]
        public double WalkSeconds { get; private set; }
    }

    // 새 엔진의 값을 서버 모양 그대로 담는다.
    private class HeistValues
    {
        [JsonProperty("loots", Required = Required.Always)]
        public LootSpec[] Loots { get; private set; }

        // 옛 게임은 loots의 길이가 다르면 가격표를 거절하므로 따로 둔다.
        [JsonProperty("sideLoots", Required = Required.Always)]
        public LootSpec[] SideLoots { get; private set; }

        [JsonProperty("purchases", Required = Required.Always)]
        public Dictionary<HeistPurchase, PurchaseSpec> Purchases { get; private set; }

        // 옛 게임은 모르는 구매가 purchases에 있으면 가격표를 거절하므로 따로 둔다.
        [JsonProperty("trainings", Required = Required.Always)]
        public Dictionary<HeistPurchase, PurchaseSpec> Trainings { get; private set; }

        [JsonProperty("shopItems", Required = Required.Always)]
        public ShopItemSpec[] ShopItems { get; private set; }

        [JsonProperty("tuning", Required = Required.Always)]
        public HeistTuning Tuning { get; private set; }

        // 게임이 서버 값보다 먼저 올라가도 열리게, 없으면 HenchmanTuning에 적힌 값을 쓴다.
        [JsonProperty("henchmen", Required = Required.DisallowNull)]
        public HenchmanTuning Henchmen { get; private set; } = new();
    }

    // 도메인 형식에는 JSON 표시를 달 수 없어, 값이 빠지면 거절하는 조건을 여기서 건다.
    // 비울 수 있는 값도 항목은 있어야 한다.
    private class RequiredDomainResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);
            if (member.DeclaringType.Assembly == typeof(HeistPriceTable).Assembly
                && !s_optionalNames.Contains(member.Name))
            {
                bool canBeNull = Nullable.GetUnderlyingType(property.PropertyType) != null;
                property.Required = canBeNull ? Required.AllowNull : Required.Always;
            }

            return property;
        }
    }
}
