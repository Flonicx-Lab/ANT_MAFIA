using UnityEngine;

// 장물 하나를 열고 놓는 상점 줄이다.
public class LootShopRow : MonoBehaviour
{
    public const string PlacingClosedText = "달을 열어 더 놓지 않는다";

    private static readonly string[] s_lootNames = { "각설탕", "도넛", "수박", "자동차", "달" };

    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;
    [SerializeField] private LootKind _kind;

    private HeistGame _game;
    private LootSpec _spec;
    private bool _isPlacing;
    private HeistTuning _tuning;

    private bool IsUnlocked => _kind <= _game.UnlockedLoot;

    public static string FindName(LootKind kind) => s_lootNames[(int)kind];

    private void OnEnable()
    {
        _button.Pressed += OnButtonPressed;
    }

    private void Update()
    {
        // 누른 채 판을 멈추면 떼는 알림이 오지 않아, 멈춘 동안 저절로 놓일 수 있다.
        if (_isPlacing && _button.IsHeld && Time.timeScale > 0f)
        {
            _game.PlaceLoot(_kind);
        }
    }

    private void OnDisable()
    {
        _button.Pressed -= OnButtonPressed;
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _spec = prices.Loots[(int)_kind];
        _tuning = prices.Tuning;
    }

    public void Refresh()
    {
        _row.Show(CreateContent());
    }

    // 여는 누름을 떼지 않았을 때 이어서 놓지 않도록, 누르는 순간에 할 일을 정한다.
    private void OnButtonPressed()
    {
        _isPlacing = IsUnlocked;

        if (_isPlacing)
        {
            _game.PlaceLoot(_kind);
            return;
        }

        _game.UnlockNextLoot();
    }

    private ShopRowContent CreateContent()
    {
        if (_game.StageIndex < (int)_kind)
        {
            return CreateLockedContent(ShopRowContent.DescribeStageLock((int)_kind));
        }

        if (_kind > _game.UnlockedLoot + 1)
        {
            return CreateLockedContent($"{s_lootNames[(int)_kind - 1]}부터 연다");
        }

        if (_game.IsPlacingClosed && _kind != LootKind.Moon)
        {
            return CreateLockedContent(PlacingClosedText);
        }

        ShopRowContent content = new()
        {
            Name = s_lootNames[(int)_kind],
            Detail = $"조각 {_spec.Pieces:#,##0}개",
            Tip = $"{_spec.Cells}칸을 차지하고 조각 하나에 ${_spec.PiecePrice:#,##0.##}이다{DescribeBlock()}{DescribeEvolution()}"
        };

        if (IsUnlocked && _kind == LootKind.Moon)
        {
            content.PriceText = "열었다";
            return content;
        }

        ApplyOffer(content);

        return content;
    }

    // 무겁지 않은 장물은 구멍을 막는 시간도 짧아 알리지 않는다.
    private string DescribeBlock()
    {
        if (_spec.PieceWeightRatio <= 1d)
        {
            return string.Empty;
        }

        string block = _spec.HoleBlockSeconds > 0d
            ? $". 통째로 들면 구멍이 {_spec.HoleBlockSeconds:0.##}초 막힌다"
            : string.Empty;

        return $"\n무거워서 느리게 나른다{block}";
    }

    // 달은 진화를 만들지 않는다.
    private string DescribeEvolution()
    {
        if (_kind == LootKind.Moon)
        {
            return string.Empty;
        }

        // 진화 순서는 장물 순서와 같고 앞에 None이 하나 있다.
        string skill = AntGuide.DescribeSkill((AntEvolution)((int)_kind + 1), _tuning);

        return $"\n{_tuning.CarriesToEvolve}번 나르면 {skill}";
    }

    private void ApplyOffer(ShopRowContent content)
    {
        bool hasRoom = !IsUnlocked || _game.HasRoom(_kind);
        decimal cost = IsUnlocked ? _spec.PlaceCost : _spec.OpenCost;

        content.Cost = cost;
        content.IsAffordable = _game.CanPay(new Money(cost));
        bool isOnCredit = IsUnlocked && _game.CanPlaceOnCredit(_kind);
        content.IsAvailable = (content.IsAffordable || isOnCredit) && hasRoom;
        content.CountText = isOnCredit ? "외상" : IsUnlocked ? "놓기" : "열기";

        if (!hasRoom)
        {
            content.CountText = "자리 없음";
        }
    }

    private ShopRowContent CreateLockedContent(string reason)
    {
        return new ShopRowContent { Name = s_lootNames[(int)_kind], Detail = reason, IsLocked = true };
    }
}
