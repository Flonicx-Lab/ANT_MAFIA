using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

// 한 판 동안 바뀌지 않는 서버 기획표를 담고 게임 규칙으로 옮긴다.
public class GameConfig
{
    private const int StageCount = 5;
    private const int AntCount = 2;
    private const int GradeCount = 3;
    private const int UpgradeCount = 3;
    private const double ChanceSumTolerance = 0.000001;
    private const int PercentScale = 100;
    private const int HireCostDigits = 6;
    private const string CarrierId = "carrier";
    private const string SoldierId = "strong";
    private const string CommonId = "common";
    private const string RareId = "rare";
    private const string LegendaryId = "legendary";
    private const int LootCount = 5;
    private const int PurchaseCount = 12;
    private const int ShopItemCount = 10;

    // 효과가 있는 암시장 물건이다. 나머지는 사도 달라지는 것이 없어 게임에 넘기지 않는다.
    private static readonly ShopItem[] s_effectiveShopItems =
    {
        ShopItem.LeatherBag, ShopItem.HoneyRoad, ShopItem.SecondHole, ShopItem.Bargain
    };

    private static readonly JsonSerializerSettings s_settings = new JsonSerializerSettings
    {
        ContractResolver = new RequiredDomainResolver()
    };

    [JsonProperty("version", Required = Required.Always)]
    public int Version { get; private set; }

    [JsonProperty("hire", Required = Required.Always)]
    public HireRule Hire { get; private set; }

    [JsonProperty("stages", Required = Required.Always)]
    public IReadOnlyList<Stage> Stages { get; private set; }

    [JsonProperty("ants", Required = Required.Always)]
    public IReadOnlyList<Ant> Ants { get; private set; }

    [JsonProperty("grades", Required = Required.Always)]
    public IReadOnlyList<Grade> Grades { get; private set; }

    [JsonProperty("upgradePriceMultipliers", Required = Required.Always)]
    public IReadOnlyList<double> UpgradePriceMultipliers { get; private set; }

    public HeistPriceTable HeistPrices { get; private set; }

    [JsonProperty("heist", Required = Required.Always)]
    private HeistValues Heist { get; set; }

    // 서버 응답은 최신 버전 한 행만 든 배열이다. 값이 하나라도 빠지거나 0 이하면 InvalidDataException을 던진다.
    public static GameConfig Parse(string json)
    {
        GameConfig[] configs;
        try
        {
            configs = JsonConvert.DeserializeObject<GameConfig[]>(json, s_settings);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("기획표에 빠졌거나 형식이 틀린 값이 있습니다.", exception);
        }

        if (configs == null || configs.Length != 1)
        {
            throw new InvalidDataException("서버에 기획표가 없습니다.");
        }

        configs[0].Validate();
        configs[0].ValidateHeist();
        configs[0].HeistPrices = configs[0].CreateHeistPrices();
        return configs[0];
    }

    // 영입 한 번마다 늘어나는 영입가 계수는 단계가 오를 때마다 stageDecay배로 줄어든다.
    public RunRules CreateRunRules()
    {
        var stageRules = new List<StageRule>();
        for (int i = 0; i < Stages.Count; i++)
        {
            double hireCostGrowth = Hire.CostIncrease * Math.Pow(Hire.StageDecay, i);
            stageRules.Add(new StageRule(
                (decimal)Stages[i].PiecePrice,
                (decimal)Math.Round(hireCostGrowth, HireCostDigits),
                (decimal)Stages[i].RequiredStrength,
                (decimal)Stages[i].BodyPrice));
        }

        var kindRulesByKind = new Dictionary<AntKind, AntKindRule>
        {
            [AntKind.Carrier] = CreateKindRule(CarrierId),
            [AntKind.Soldier] = CreateKindRule(SoldierId),
        };
        var gradeRulesByGrade = new Dictionary<AntGrade, GradeRule>
        {
            [AntGrade.Common] = CreateGradeRule(CommonId),
            [AntGrade.Rare] = CreateGradeRule(RareId),
            [AntGrade.Legendary] = CreateGradeRule(LegendaryId),
        };

        return new RunRules(
            stageRules,
            kindRulesByKind,
            gradeRulesByGrade,
            UpgradePriceMultipliers.Select(multiplier => (decimal)multiplier));
    }

    private GradeRule CreateGradeRule(string id)
    {
        Grade grade = Grades.First(candidate => candidate.Id == id);

        return new GradeRule(
            (int)Math.Round(grade.Chance * PercentScale),
            (decimal)grade.CargoMultiplier,
            (decimal)grade.StrengthMultiplier);
    }

    private AntKindRule CreateKindRule(string id)
    {
        Ant ant = FindAnt(id);

        return new AntKindRule((decimal)ant.Cargo, (decimal)ant.Strength);
    }

    private Ant FindAnt(string id)
    {
        return Ants.First(candidate => candidate.Id == id);
    }

    private void Validate()
    {
        bool hasAllLists = Hire != null && Stages != null && Ants != null && Grades != null && UpgradePriceMultipliers != null;
        if (!hasAllLists)
        {
            throw new InvalidDataException("기획표에 비어 있는 항목이 있습니다.");
        }

        bool hasAllRows = Stages.Count == StageCount && Ants.Count == AntCount
            && Grades.Count == GradeCount && UpgradePriceMultipliers.Count == UpgradeCount;
        if (!hasAllRows)
        {
            throw new InvalidDataException("기획표의 항목 수가 게임과 다릅니다.");
        }

        string[] antIds = { CarrierId, SoldierId };
        string[] gradeIds = { CommonId, RareId, LegendaryId };
        bool hasKnownIds = antIds.All(id => Ants.Any(ant => ant.Id == id))
            && gradeIds.All(id => Grades.Any(grade => grade.Id == id));
        if (!hasKnownIds)
        {
            throw new InvalidDataException("기획표에 게임이 쓰는 개미나 등급이 없습니다.");
        }

        bool isWholePercent = Grades.All(grade => Math.Abs(grade.Chance * PercentScale - Math.Round(grade.Chance * PercentScale)) < ChanceSumTolerance * PercentScale);
        if (!isWholePercent || Math.Abs(Grades.Sum(grade => grade.Chance) - 1) > ChanceSumTolerance)
        {
            throw new InvalidDataException("기획표의 등급 확률이 정수 퍼센트가 아니거나 합이 1이 아닙니다.");
        }

        IEnumerable<double> numbers = new[] { Version, Hire.CostIncrease, Hire.StageDecay }
            .Concat(UpgradePriceMultipliers)
            .Concat(Stages.SelectMany(stage => new[] { stage.PiecePrice, stage.RequiredStrength, stage.BodyPrice }))
            .Concat(Ants.SelectMany(ant => new[] { ant.Cargo, ant.Strength }))
            .Concat(Grades.SelectMany(grade => new[]
            {
                grade.Chance, grade.CargoMultiplier, grade.StrengthMultiplier
            }));
        if (numbers.Any(number => number <= 0))
        {
            throw new InvalidDataException("기획표에 0 이하의 값이 있습니다.");
        }
    }

    private void ValidateHeist()
    {
        bool hasAllRows = Heist.Loots.Length == LootCount && Heist.ShopItems.Length == ShopItemCount
            && Heist.Purchases.Count == PurchaseCount
            && Enum.GetValues(typeof(HeistPurchase)).Cast<HeistPurchase>().All(Heist.Purchases.ContainsKey)
            && Enum.GetValues(typeof(ShopItem)).Cast<ShopItem>()
                .All(item => Heist.ShopItems.Any(spec => spec != null && spec.Item == item));
        if (!hasAllRows || Heist.Loots.Any(loot => loot == null) || Heist.Purchases.Values.Any(spec => spec == null))
        {
            throw new InvalidDataException("기획표의 새 항목 수가 게임과 다릅니다.");
        }

        if (ListPositiveHeistNumbers().Any(number => number <= 0))
        {
            throw new InvalidDataException("기획표의 새 값에 0 이하의 값이 있습니다.");
        }

        // 처음 구역, 처음 장물, 마지막 장물(지구)은 내지 않는 값이 있어 0을 받는다.
        decimal[] freeCosts =
        {
            Stages[0].ExpandCost, Heist.Loots[0].OpenCost, Heist.Loots[0].PlaceCost, Heist.Loots[LootCount - 1].PlaceCost
        };
        bool hasUnknownStage = Heist.Purchases.Values.Any(spec => spec.StageIndex < 0 || spec.StageIndex >= StageCount);
        if (freeCosts.Any(cost => cost < 0) || hasUnknownStage)
        {
            throw new InvalidDataException("기획표의 새 값이 범위를 벗어났습니다.");
        }
    }

    private IEnumerable<double> ListPositiveHeistNumbers()
    {
        IEnumerable<double> stageNumbers = Stages
            .SelectMany(stage => new[] { stage.Cells, stage.WalkSeconds })
            .Concat(Stages.Skip(1).Select(stage => (double)stage.ExpandCost));
        IEnumerable<double> lootNumbers = Heist.Loots
            .SelectMany(loot => new[]
            {
                loot.Cells, loot.Pieces, (double)loot.PiecePrice, loot.BiteSeconds, loot.BiteSpots
            })
            .Concat(Heist.Loots.Skip(1).Select(loot => (double)loot.OpenCost))
            .Concat(Heist.Loots.Skip(1).Take(LootCount - 2).Select(loot => (double)loot.PlaceCost));
        IEnumerable<double> purchaseNumbers = Heist.Purchases.Values
            .SelectMany(spec => new[] { (double)spec.FirstCost, (double)spec.CostGrowth, spec.MaxCount });
        IEnumerable<double> shopNumbers = Heist.ShopItems
            .SelectMany(spec => new[] { (double)spec.FirstCost, (double)spec.CostGrowth, spec.MaxCount });
        IEnumerable<double> tuningNumbers = typeof(HeistTuning).GetProperties()
            .Select(property => Convert.ToDouble(property.GetValue(Heist.Tuning)));

        return stageNumbers.Concat(lootNumbers).Concat(purchaseNumbers).Concat(shopNumbers).Concat(tuningNumbers);
    }

    private HeistPriceTable CreateHeistPrices()
    {
        return new HeistPriceTable
        {
            Stages = Stages
                .Select(stage => new StageSpec
                {
                    ExpandCost = stage.ExpandCost,
                    Cells = stage.Cells,
                    WalkSeconds = stage.WalkSeconds
                })
                .ToArray(),
            Loots = Heist.Loots,
            Purchases = Heist.Purchases,
            ShopItems = Heist.ShopItems.Where(spec => s_effectiveShopItems.Contains(spec.Item)).ToArray(),
            Tuning = Heist.Tuning
        };
    }

    // 영입가를 정하는 계수를 담는다.
    public class HireRule
    {
        [JsonProperty("costIncrease", Required = Required.Always)]
        public double CostIncrease { get; private set; }

        [JsonProperty("stageDecay", Required = Required.Always)]
        public double StageDecay { get; private set; }
    }

    // 표적 하나의 가격과 목표를 담는다.
    public class Stage
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty("piecePrice", Required = Required.Always)]
        public double PiecePrice { get; private set; }

        [JsonProperty("requiredStrength", Required = Required.Always)]
        public double RequiredStrength { get; private set; }

        [JsonProperty("bodyPrice", Required = Required.Always)]
        public double BodyPrice { get; private set; }

        [JsonProperty("expandCost", Required = Required.Always)]
        public decimal ExpandCost { get; private set; }

        [JsonProperty("cells", Required = Required.Always)]
        public int Cells { get; private set; }

        [JsonProperty("walkSeconds", Required = Required.Always)]
        public double WalkSeconds { get; private set; }
    }

    // 개미 종류 하나의 기본 능력치를 담는다.
    public class Ant
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty("cargo", Required = Required.Always)]
        public double Cargo { get; private set; }

        [JsonProperty("strength", Required = Required.Always)]
        public double Strength { get; private set; }
    }

    // 등급 하나의 확률과 배수를 담는다.
    public class Grade
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty("chance", Required = Required.Always)]
        public double Chance { get; private set; }

        [JsonProperty("cargoMultiplier", Required = Required.Always)]
        public double CargoMultiplier { get; private set; }

        [JsonProperty("strengthMultiplier", Required = Required.Always)]
        public double StrengthMultiplier { get; private set; }
    }

    // 새 엔진의 값을 서버 모양 그대로 담는다.
    private class HeistValues
    {
        [JsonProperty("loots", Required = Required.Always)]
        public LootSpec[] Loots { get; private set; }

        [JsonProperty("purchases", Required = Required.Always)]
        public Dictionary<HeistPurchase, PurchaseSpec> Purchases { get; private set; }

        [JsonProperty("shopItems", Required = Required.Always)]
        public ShopItemSpec[] ShopItems { get; private set; }

        [JsonProperty("tuning", Required = Required.Always)]
        public HeistTuning Tuning { get; private set; }
    }

    // 도메인 형식에는 JSON 표시를 달 수 없어, 값이 빠지면 거절하는 조건을 여기서 건다.
    private class RequiredDomainResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);
            if (member.DeclaringType.Assembly == typeof(HeistPriceTable).Assembly)
            {
                property.Required = Required.Always;
            }

            return property;
        }
    }
}
